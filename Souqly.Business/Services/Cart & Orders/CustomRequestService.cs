using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Cart___Orders
{
    public class CustomRequestService : ICustomRequestService
    {
        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private readonly ICustomRequestRepository _customRequestRepository;
        private readonly IGenericRepository<CustomRequest, int> _genericCustomRequestRepository;
        private readonly IGenericRepository<CustomRequestImage, int> _customRequestImageRepository;
        private readonly IGenericRepository<ParentOrder, int> _parentOrderRepository;
        private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
        private readonly IGenericRepository<IdempotencyKey, Guid> _idempotencyKeyRepository;
        private readonly IGenericRepository<OrderStatusHistory, int> _orderStatusHistoryRepository;

        public CustomRequestService(
            ICustomRequestRepository customRequestRepository,
            IGenericRepository<CustomRequest, int> genericCustomRequestRepository,
            IGenericRepository<CustomRequestImage, int> customRequestImageRepository,
            IGenericRepository<ParentOrder, int> parentOrderRepository,
            IGenericRepository<SellerOrder, int> sellerOrderRepository,
            IGenericRepository<IdempotencyKey, Guid> idempotencyKeyRepository,
            IGenericRepository<OrderStatusHistory, int> orderStatusHistoryRepository)
        {
            _customRequestRepository = customRequestRepository;
            _genericCustomRequestRepository = genericCustomRequestRepository;
            _customRequestImageRepository = customRequestImageRepository;
            _parentOrderRepository = parentOrderRepository;
            _sellerOrderRepository = sellerOrderRepository;
            _idempotencyKeyRepository = idempotencyKeyRepository;
            _orderStatusHistoryRepository = orderStatusHistoryRepository;
        }

        public Task<int> SubmitRequestAsync(Guid customerId, CustomRequestDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            return SubmitRequestAsync(
                customerId,
                dto.StorefrontId,
                dto.ProductId,
                dto.Description,
                dto.Quantity,
                dto.WantedByDate,
                dto.ImagePaths);
        }

        public async Task<int> SubmitRequestAsync(
            Guid customerId,
            int storefrontId,
            int? productId,
            string description,
            int quantity,
            DateTime? wantedByDate,
            IEnumerable<string> imagePaths)
        {
            if (customerId == Guid.Empty)
                throw new ArgumentException("Invalid customer.");

            if (storefrontId <= 0)
                throw new ArgumentException("Invalid storefront.");

            if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 2000)
                throw new ArgumentException("Invalid description.");

            if (quantity <= 0)
                throw new ArgumentException("Invalid quantity.");

            var paths = imagePaths?.ToList() ?? new List<string>();
            if (paths.Count > 3)
                throw new InvalidOperationException("You can upload a maximum of 3 images.");

            foreach (var path in paths)
            {
                if (string.IsNullOrWhiteSpace(path))
                    throw new ArgumentException("Invalid image path.");

                var ext = Path.GetExtension(path.Trim());
                if (!AllowedImageExtensions.Contains(ext))
                    throw new ArgumentException("Only JPG, PNG, and WebP images are allowed.");
            }

            var storefront = await _customRequestRepository.GetStorefrontByIdAsync(storefrontId);
            if (storefront == null || !string.Equals(storefront.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Storefront is not available.");

            if (!storefront.AcceptsCustomRequests)
                throw new InvalidOperationException("This seller does not accept custom requests.");

            if (productId.HasValue)
            {
                var product = await _customRequestRepository.GetProductWithStorefrontAsync(productId.Value);
                if (product == null || product.StorefrontId != storefrontId || product.IsHidden ||
                    product.Status != ProductStatus.Approved)
                    throw new InvalidOperationException("The selected product is not available.");

                if (!product.AcceptsCustomRequests)
                    throw new InvalidOperationException("This product does not accept custom requests.");
            }

            return await _customRequestRepository.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.UtcNow;

                var customRequest = new CustomRequest
                {
                    CustomerId = customerId,
                    StorefrontId = storefrontId,
                    ProductId = productId,
                    Description = description.Trim(),
                    Quantity = quantity,
                    WantedByDate = wantedByDate,
                    Status = CustomRequestStatus.Submitted,
                    SubmittedAt = now,
                    ResponseDueAt = now.AddHours(48)
                };

                _genericCustomRequestRepository.Add(customRequest);
                await _customRequestRepository.SaveChangesAsync();

                foreach (var path in paths)
                {
                    _customRequestImageRepository.Add(new CustomRequestImage
                    {
                        CustomRequestId = customRequest.Id,
                        Path = path.Trim()
                    });
                }

                await _customRequestRepository.SaveChangesAsync();
                return customRequest.Id;
            });
        }

        public async Task SendQuoteAsync(
            int customRequestId,
            Guid sellerId,
            decimal quotePrice,
            int quotePrepDays)
        {
            if (customRequestId <= 0) throw new ArgumentException("Invalid custom request.");
            if (sellerId == Guid.Empty) throw new ArgumentException("Invalid seller.");

            var customRequest = await _customRequestRepository.GetByIdWithDetailsAsync(customRequestId);
            if (customRequest == null)
                throw new KeyNotFoundException("Custom request not found.");

            if (customRequest.Storefront.SellerUserId != sellerId)
                throw new UnauthorizedAccessException("You do not own this custom request.");

            if (customRequest.Status != CustomRequestStatus.Submitted)
                throw new InvalidOperationException("This request cannot receive a quote.");

            var now = DateTime.UtcNow;
            if (now > customRequest.ResponseDueAt)
            {
                customRequest.Status = CustomRequestStatus.Expired;
                await _customRequestRepository.SaveChangesAsync();
                throw new InvalidOperationException("The response deadline has passed.");
            }

            if (quotePrice <= 0)
                throw new ArgumentException("Quote price must be greater than zero.");

            if (quotePrepDays <= 0)
                throw new ArgumentException("Preparation days must be greater than zero.");

            customRequest.QuotePrice = Math.Round(quotePrice, 2, MidpointRounding.AwayFromZero);
            customRequest.QuotePrepDays = quotePrepDays;
            customRequest.QuoteValidUntil = now.AddHours(48);
            customRequest.Status = CustomRequestStatus.Quoted;

            await _customRequestRepository.SaveChangesAsync();
        }

        public async Task DeclineRequestAsync(
            int customRequestId,
            Guid sellerId,
            string declineReason)
        {
            if (customRequestId <= 0) throw new ArgumentException("Invalid custom request.");
            if (sellerId == Guid.Empty) throw new ArgumentException("Invalid seller.");

            var customRequest = await _customRequestRepository.GetByIdWithDetailsAsync(customRequestId);
            if (customRequest == null)
                throw new KeyNotFoundException("Custom request not found.");

            if (customRequest.Storefront.SellerUserId != sellerId)
                throw new UnauthorizedAccessException("You do not own this custom request.");

            if (customRequest.Status != CustomRequestStatus.Submitted)
                throw new InvalidOperationException("This request cannot be declined.");

            var now = DateTime.UtcNow;
            if (now > customRequest.ResponseDueAt)
            {
                customRequest.Status = CustomRequestStatus.Expired;
                await _customRequestRepository.SaveChangesAsync();
                throw new InvalidOperationException("The response deadline has passed.");
            }

            if (string.IsNullOrWhiteSpace(declineReason) || declineReason.Trim().Length > 500)
                throw new ArgumentException("A valid decline reason is required.");

            customRequest.Status = CustomRequestStatus.Declined;
            customRequest.DeclineReason = declineReason.Trim();

            await _customRequestRepository.SaveChangesAsync();
        }

        public async Task AcceptQuoteAsync(int customRequestId, Guid customerId)
        {
            if (customRequestId <= 0) throw new ArgumentException("Invalid custom request.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            var customRequest = await _customRequestRepository.GetByIdWithDetailsAsync(customRequestId);
            if (customRequest == null)
                throw new KeyNotFoundException("Custom request not found.");

            if (customRequest.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this request.");

            if (customRequest.Status != CustomRequestStatus.Quoted)
                throw new InvalidOperationException("There is no quote to accept.");

            var now = DateTime.UtcNow;
            if (customRequest.QuoteValidUntil == null || now > customRequest.QuoteValidUntil)
            {
                customRequest.Status = CustomRequestStatus.Expired;
                await _customRequestRepository.SaveChangesAsync();
                throw new InvalidOperationException("This quote has expired.");
            }

            customRequest.Status = CustomRequestStatus.Accepted;
            await _customRequestRepository.SaveChangesAsync();
        }

        public Task RejectQuoteAsync(int customRequestId, Guid customerId) =>
            WithdrawInternalAsync(customRequestId, customerId, onlyQuoted: true);

        public Task WithdrawRequestAsync(int customRequestId, Guid customerId) =>
            WithdrawInternalAsync(customRequestId, customerId, onlyQuoted: false);

        public async Task<int> ConvertToOrderAsync(
            int customRequestId,
            Guid customerId,
            Guid idempotencyKey,
            int hubId,
            decimal deliveryFee,
            decimal commissionRate)
        {
            if (customRequestId <= 0) throw new ArgumentException("Invalid custom request.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");
            if (idempotencyKey == Guid.Empty) throw new ArgumentException("Invalid idempotency key.");
            if (hubId <= 0) throw new ArgumentException("Invalid hub.");
            if (deliveryFee < 0) throw new ArgumentException("Invalid delivery fee.");
            if (commissionRate < 0 || commissionRate > 1) throw new ArgumentException("Invalid commission rate.");

            var existingKey = await _idempotencyKeyRepository.GetByIdAsync(idempotencyKey);
            if (existingKey != null)
            {
                var existingOrder = await _parentOrderRepository.GetByIdAsync(existingKey.ParentOrderId);
                if (existingOrder == null || existingOrder.CustomerId != customerId)
                    throw new InvalidOperationException("Invalid conversion request.");

                return existingOrder.Id;
            }

            var customRequest = await _customRequestRepository.GetByIdWithDetailsAsync(customRequestId);
            if (customRequest == null)
                throw new KeyNotFoundException("Custom request not found.");

            if (customRequest.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this custom request.");

            if (customRequest.Status == CustomRequestStatus.ConvertedToOrder)
            {
                var alreadyConverted = await _customRequestRepository.GetConvertedSellerOrderAsync(customRequestId);
                if (alreadyConverted != null)
                    return alreadyConverted.ParentOrderId;

                throw new InvalidOperationException("This custom request has already been converted.");
            }

            if (customRequest.Status != CustomRequestStatus.Accepted)
                throw new InvalidOperationException("Quote must be accepted before converting to an order.");

            if (!customRequest.QuotePrice.HasValue || customRequest.QuotePrice.Value <= 0 ||
                !customRequest.QuotePrepDays.HasValue || customRequest.QuotePrepDays.Value <= 0)
                throw new InvalidOperationException("Custom request quote is incomplete.");

            var hub = await _customRequestRepository.GetActiveHubWithDetailsAsync(hubId);
            if (hub == null)
                throw new InvalidOperationException("Selected hub is not active or does not exist.");

            return await _customRequestRepository.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.UtcNow;
                var subtotal = customRequest.QuotePrice.Value;
                var prepDays = customRequest.QuotePrepDays.Value;
                var grandTotal = subtotal + deliveryFee;
                var commissionBasis = grandTotal;
                var commissionAmount = Math.Round(commissionBasis * commissionRate, 2, MidpointRounding.AwayFromZero);
                var (edd, handIn) = OrderDomainHelper.CalculateDeliveryDates(now, prepDays, hub);

                var parentOrder = new ParentOrder
                {
                    CustomerId = customerId,
                    Reference = OrderDomainHelper.GenerateReference("SOQ"),
                    GrandTotal = grandTotal,
                    Status = ParentOrderStatus.Open,
                    EstimatedDeliveryDate = edd,
                    CreatedAt = now
                };

                _parentOrderRepository.Add(parentOrder);
                await _customRequestRepository.SaveChangesAsync();

                _idempotencyKeyRepository.Add(new IdempotencyKey
                {
                    Key = idempotencyKey,
                    ParentOrderId = parentOrder.Id,
                    CreatedAt = now
                });

                var sellerOrder = new SellerOrder
                {
                    ParentOrderId = parentOrder.Id,
                    StorefrontId = customRequest.StorefrontId,
                    HubId = hubId,
                    CustomRequestId = customRequest.Id,
                    Reference = OrderDomainHelper.GenerateReference("SLO"),
                    Status = SellerOrderStatus.Accepted,
                    PaymentMethod = PaymentMethod.Online,
                    Subtotal = subtotal,
                    DeliveryFee = deliveryFee,
                    DepositAmount = 0m,
                    CodBalance = 0m,
                    CommissionRate = commissionRate,
                    CommissionBasis = commissionBasis,
                    CommissionAmount = commissionAmount,
                    AcceptedAt = now,
                    PrepDays = prepDays,
                    EstimatedDeliveryDate = edd,
                    HandInDate = handIn
                };

                var itemName = customRequest.Product != null
                    ? (customRequest.Product.NameEn ?? customRequest.Product.NameAr ?? customRequest.Description)
                    : customRequest.Description;

                if (itemName.Length > 200)
                    itemName = itemName[..200];

                sellerOrder.OrderItems.Add(new OrderItem
                {
                    ProductId = customRequest.ProductId,
                    Quantity = customRequest.Quantity,
                    UnitPriceSnapshot = Math.Round(subtotal / customRequest.Quantity, 2, MidpointRounding.AwayFromZero),
                    ProductNameSnapshot = itemName,
                    PrepDaysSnapshot = prepDays
                });

                _sellerOrderRepository.Add(sellerOrder);
                customRequest.Status = CustomRequestStatus.ConvertedToOrder;
                await _customRequestRepository.SaveChangesAsync();

                _orderStatusHistoryRepository.Add(new OrderStatusHistory
                {
                    SellerOrderId = sellerOrder.Id,
                    FromStatus = "Created",
                    ToStatus = SellerOrderStatus.Accepted.ToString(),
                    ChangedByUserId = customerId,
                    Reason = "Custom request quote paid and converted to order.",
                    At = now
                });

                await _customRequestRepository.SaveChangesAsync();
                return parentOrder.Id;
            });
        }

        public async Task<int> ExpireOverdueRequestsAsync()
        {
            var overdue = await _customRequestRepository.GetOverdueRequestsAsync(DateTime.UtcNow);
            foreach (var request in overdue)
            {
                request.Status = CustomRequestStatus.Expired;
            }

            if (overdue.Count > 0)
                await _customRequestRepository.SaveChangesAsync();

            return overdue.Count;
        }

        public async Task<CustomRequestDto?> GetByIdAsync(int customRequestId, Guid userId)
        {
            if (customRequestId <= 0 || userId == Guid.Empty) return null;

            var customRequest = await _customRequestRepository.GetByIdWithDetailsAsync(customRequestId);
            if (customRequest == null) return null;

            if (customRequest.CustomerId != userId && customRequest.Storefront.SellerUserId != userId)
                return null;

            int? convertedParentOrderId = null;
            if (customRequest.Status == CustomRequestStatus.ConvertedToOrder)
            {
                var converted = await _customRequestRepository.GetConvertedSellerOrderAsync(customRequestId);
                convertedParentOrderId = converted?.ParentOrderId;
            }

            return OrderDomainHelper.MapToCustomRequestDto(customRequest, convertedParentOrderId);
        }

        public async Task<IReadOnlyList<CustomRequestDto>> GetCustomerRequestsAsync(Guid customerId)
        {
            if (customerId == Guid.Empty) return Array.Empty<CustomRequestDto>();

            var requests = await _customRequestRepository.GetByCustomerIdAsync(customerId);
            return requests.Select(r => OrderDomainHelper.MapToCustomRequestDto(r)).ToList();
        }

        public async Task<IReadOnlyList<CustomRequestDto>> GetSellerRequestsAsync(Guid sellerId)
        {
            if (sellerId == Guid.Empty) return Array.Empty<CustomRequestDto>();

            var requests = await _customRequestRepository.GetBySellerUserIdAsync(sellerId);
            return requests.Select(r => OrderDomainHelper.MapToCustomRequestDto(r)).ToList();
        }

        private async Task WithdrawInternalAsync(int customRequestId, Guid customerId, bool onlyQuoted)
        {
            if (customRequestId <= 0) throw new ArgumentException("Invalid custom request.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            var customRequest = await _customRequestRepository.GetByIdWithDetailsAsync(customRequestId);
            if (customRequest == null)
                throw new KeyNotFoundException("Custom request not found.");

            if (customRequest.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this request.");

            if (onlyQuoted)
            {
                if (customRequest.Status != CustomRequestStatus.Quoted)
                    throw new InvalidOperationException("There is no quote to reject.");
            }
            else if (customRequest.Status != CustomRequestStatus.Submitted &&
                     customRequest.Status != CustomRequestStatus.Quoted)
            {
                throw new InvalidOperationException("Only submitted or quoted requests can be withdrawn.");
            }

            customRequest.Status = CustomRequestStatus.Withdrawn;
            await _customRequestRepository.SaveChangesAsync();
        }
    }
}
