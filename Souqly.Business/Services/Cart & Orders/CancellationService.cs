using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Cart___Orders
{
    public class CancellationService : ICancellationService
    {
        private readonly ICancellationRepository _cancellationRepository;

        public CancellationService(ICancellationRepository cancellationRepository)
        {
            _cancellationRepository = cancellationRepository;
        }

        public Task RequestCancellationAsync(Guid customerId, CancellationRequestDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            return RequestCancellationAsync(dto.SellerOrderId, customerId, dto.Reason);
        }

        public async Task RequestCancellationAsync(int sellerOrderId, Guid customerId, string? reason)
        {
            if (sellerOrderId <= 0) throw new ArgumentException("Invalid seller order.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            if (reason?.Trim().Length > 500)
                throw new ArgumentException("Cancellation reason cannot exceed 500 characters.");

            var sellerOrder = await _cancellationRepository.GetSellerOrderWithOrderAndItemsAsync(sellerOrderId);
            if (sellerOrder == null)
                throw new KeyNotFoundException("Seller order not found.");

            if (sellerOrder.ParentOrder.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this order.");

            if (sellerOrder.Status != SellerOrderStatus.Accepted &&
                sellerOrder.Status != SellerOrderStatus.Processing)
                throw new InvalidOperationException("Cancellation requests are only allowed for Accepted or Processing orders before shipment to the hub.");

            if (await _cancellationRepository.HasActiveRequestAsync(sellerOrderId))
                throw new InvalidOperationException("An active cancellation request already exists for this order.");

            _cancellationRepository.AddCancellationRequest(new CancellationRequest
            {
                SellerOrderId = sellerOrderId,
                RequestedByUserId = customerId,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                Status = CancellationStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });

            await _cancellationRepository.SaveChangesAsync();
        }

        public async Task ApproveCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string? decisionReason,
            string restockOutcome)
        {
            if (cancellationRequestId <= 0) throw new ArgumentException("Invalid cancellation request.");
            if (decidedByUserId == Guid.Empty) throw new ArgumentException("Invalid actor.");
            if (string.IsNullOrWhiteSpace(restockOutcome) || restockOutcome.Trim().Length > 30)
                throw new ArgumentException("A valid restock outcome is required (max 30 characters).");

            if (decisionReason?.Trim().Length > 500)
                throw new ArgumentException("Decision reason cannot exceed 500 characters.");

            var cancellationRequest = await _cancellationRepository.GetByIdWithOrderAsync(cancellationRequestId);
            if (cancellationRequest == null)
                throw new KeyNotFoundException("Cancellation request not found.");

            var sellerOrder = cancellationRequest.SellerOrder;
            var isOwningSeller = sellerOrder.Storefront.SellerUserId == decidedByUserId;
            var isAdmin = !isOwningSeller && await _cancellationRepository.IsAdministratorAsync(decidedByUserId);

            if (!isOwningSeller && !isAdmin)
                throw new UnauthorizedAccessException("You are not authorized to decide this cancellation request.");

            if (cancellationRequest.Status == CancellationStatus.Escalated)
            {
                if (!isAdmin)
                    throw new UnauthorizedAccessException("Only an administrator can resolve an escalated cancellation request.");
            }
            else if (cancellationRequest.Status != CancellationStatus.Pending)
            {
                throw new InvalidOperationException("This request has already been decided.");
            }

            if (sellerOrder.Status == SellerOrderStatus.Cancelled ||
                sellerOrder.Status == SellerOrderStatus.Completed ||
                sellerOrder.Status == SellerOrderStatus.Shipped ||
                sellerOrder.Status == SellerOrderStatus.AwaitingPayment)
                throw new InvalidOperationException("This order cannot be cancelled.");

            if (!isAdmin && (sellerOrder.Status == SellerOrderStatus.InboundToHub || sellerOrder.Status == SellerOrderStatus.AtHub))
                throw new InvalidOperationException("Orders already sent to the hub require administrator exception approval.");

            await _cancellationRepository.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.UtcNow;
                var oldStatus = sellerOrder.Status;
                var normalizedOutcome = restockOutcome.Trim();

                cancellationRequest.Status = CancellationStatus.Approved;
                cancellationRequest.DecidedByUserId = decidedByUserId;
                cancellationRequest.DecisionReason = string.IsNullOrWhiteSpace(decisionReason) ? null : decisionReason.Trim();
                cancellationRequest.DecidedAt = now;
                cancellationRequest.RestockOutcome = normalizedOutcome;

                sellerOrder.Status = SellerOrderStatus.Cancelled;

                bool shouldRestoreStock = oldStatus is SellerOrderStatus.Pending or SellerOrderStatus.Accepted or SellerOrderStatus.Processing
                    || string.Equals(normalizedOutcome, "Restocked", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(normalizedOutcome, "Restored", StringComparison.OrdinalIgnoreCase);

                if (shouldRestoreStock && !string.Equals(normalizedOutcome, "None", StringComparison.OrdinalIgnoreCase))
                {
                    var productIds = sellerOrder.OrderItems
                        .Where(oi => oi.ProductId.HasValue)
                        .Select(oi => oi.ProductId!.Value)
                        .ToList();

                    var products = (await _cancellationRepository.GetProductsByIdsAsync(productIds))
                        .ToDictionary(p => p.Id);

                    foreach (var item in sellerOrder.OrderItems)
                    {
                        if (item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var product))
                            product.Stock += item.Quantity;
                    }
                }

                _cancellationRepository.AddStatusHistory(new OrderStatusHistory
                {
                    SellerOrderId = sellerOrder.Id,
                    FromStatus = oldStatus.ToString(),
                    ToStatus = SellerOrderStatus.Cancelled.ToString(),
                    ChangedByUserId = decidedByUserId,
                    Reason = cancellationRequest.DecisionReason ?? "Cancellation approved",
                    At = now
                });

                OrderDomainHelper.RecalculateParentOrder(sellerOrder.ParentOrder);
                await _cancellationRepository.SaveChangesAsync();
            });
        }

        public async Task RejectCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string decisionReason)
        {
            if (cancellationRequestId <= 0) throw new ArgumentException("Invalid cancellation request.");
            if (decidedByUserId == Guid.Empty) throw new ArgumentException("Invalid actor.");
            if (string.IsNullOrWhiteSpace(decisionReason) || decisionReason.Trim().Length > 500)
                throw new ArgumentException("A valid rejection reason is required (max 500 characters).");

            var cancellationRequest = await _cancellationRepository.GetByIdWithOrderAsync(cancellationRequestId);
            if (cancellationRequest == null)
                throw new KeyNotFoundException("Cancellation request not found.");

            var isOwningSeller = cancellationRequest.SellerOrder.Storefront.SellerUserId == decidedByUserId;
            var isAdmin = !isOwningSeller && await _cancellationRepository.IsAdministratorAsync(decidedByUserId);

            if (!isOwningSeller && !isAdmin)
                throw new UnauthorizedAccessException("You are not authorized to decide this cancellation request.");

            if (cancellationRequest.Status == CancellationStatus.Escalated)
            {
                if (!isAdmin)
                    throw new UnauthorizedAccessException("Only an administrator can resolve an escalated cancellation request.");
            }
            else if (cancellationRequest.Status != CancellationStatus.Pending)
            {
                throw new InvalidOperationException("This request has already been decided.");
            }

            cancellationRequest.Status = CancellationStatus.Rejected;
            cancellationRequest.DecidedByUserId = decidedByUserId;
            cancellationRequest.DecisionReason = decisionReason.Trim();
            cancellationRequest.DecidedAt = DateTime.UtcNow;

            await _cancellationRepository.SaveChangesAsync();
        }

        public async Task WithdrawCancellationAsync(int cancellationRequestId, Guid customerId)
        {
            if (cancellationRequestId <= 0) throw new ArgumentException("Invalid cancellation request.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            var cancellationRequest = await _cancellationRepository.GetByIdWithOrderAsync(cancellationRequestId);
            if (cancellationRequest == null)
                throw new KeyNotFoundException("Cancellation request not found.");

            if (cancellationRequest.RequestedByUserId != customerId)
                throw new UnauthorizedAccessException("You do not own this cancellation request.");

            if (cancellationRequest.Status != CancellationStatus.Pending)
                throw new InvalidOperationException("Only pending cancellation requests can be withdrawn.");

            if (cancellationRequest.SellerOrder.Status is SellerOrderStatus.InboundToHub
                or SellerOrderStatus.AtHub or SellerOrderStatus.Shipped or SellerOrderStatus.Completed)
                throw new InvalidOperationException("Cannot withdraw after the order has been sent to the hub.");

            cancellationRequest.Status = CancellationStatus.Withdrawn;
            cancellationRequest.DecidedByUserId = customerId;
            cancellationRequest.DecidedAt = DateTime.UtcNow;
            cancellationRequest.DecisionReason = "Withdrawn by customer.";

            await _cancellationRepository.SaveChangesAsync();
        }

        public async Task EscalateCancellationAsync(int cancellationRequestId, Guid customerId)
        {
            if (cancellationRequestId <= 0) throw new ArgumentException("Invalid cancellation request.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            var cancellationRequest = await _cancellationRepository.GetByIdWithOrderAsync(cancellationRequestId);
            if (cancellationRequest == null)
                throw new KeyNotFoundException("Cancellation request not found.");

            if (cancellationRequest.RequestedByUserId != customerId)
                throw new UnauthorizedAccessException("You do not own this cancellation request.");

            if (cancellationRequest.Status != CancellationStatus.Rejected)
                throw new InvalidOperationException("Only rejected cancellation requests can be escalated.");

            if (await _cancellationRepository.HasActiveRequestAsync(cancellationRequest.SellerOrderId))
                throw new InvalidOperationException("An active cancellation request already exists for this order.");

            cancellationRequest.Status = CancellationStatus.Escalated;
            await _cancellationRepository.SaveChangesAsync();
        }

        public async Task<int> EscalateTimedOutRequestsAsync(int timeoutHours = 48)
        {
            if (timeoutHours <= 0) throw new ArgumentOutOfRangeException(nameof(timeoutHours));

            var cutoff = DateTime.UtcNow.AddHours(-timeoutHours);
            var timedOut = await _cancellationRepository.GetTimedOutPendingRequestsAsync(cutoff);
            foreach (var request in timedOut)
            {
                request.Status = CancellationStatus.Escalated;
            }

            if (timedOut.Count > 0)
                await _cancellationRepository.SaveChangesAsync();

            return timedOut.Count;
        }

        public async Task<IReadOnlyList<CancellationRequestDto>> GetSellerCancellationRequestsAsync(Guid sellerId)
        {
            if (sellerId == Guid.Empty) return Array.Empty<CancellationRequestDto>();

            var requests = await _cancellationRepository.GetBySellerUserIdAsync(sellerId);
            return requests.Select(OrderDomainHelper.MapToCancellationDto).ToList();
        }

        public async Task<IReadOnlyList<CancellationRequestDto>> GetCustomerCancellationRequestsAsync(Guid customerId)
        {
            if (customerId == Guid.Empty) return Array.Empty<CancellationRequestDto>();

            var requests = await _cancellationRepository.GetByCustomerIdAsync(customerId);
            return requests.Select(OrderDomainHelper.MapToCancellationDto).ToList();
        }

        public async Task<IReadOnlyList<CancellationRequestDto>> GetEscalatedCancellationRequestsAsync()
        {
            var requests = await _cancellationRepository.GetEscalatedRequestsAsync();
            return requests.Select(OrderDomainHelper.MapToCancellationDto).ToList();
        }
    }
}
