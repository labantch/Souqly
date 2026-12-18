using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Cart___Orders
{
    public class SellerOrderService : ISellerOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IGenericRepository<OrderStatusHistory, int> _orderStatusHistoryRepository;
        private readonly IEarningsService _earningsService;

        public SellerOrderService(
            IOrderRepository orderRepository,
            IGenericRepository<OrderStatusHistory, int> orderStatusHistoryRepository,
            IEarningsService earningsService)
        {
            _orderRepository = orderRepository;
            _orderStatusHistoryRepository = orderStatusHistoryRepository;
            _earningsService = earningsService;
        }

        public async Task AcceptOrderAsync(int sellerOrderId, Guid sellerId)
        {
            if (sellerOrderId <= 0) throw new ArgumentException("Invalid seller order.");
            if (sellerId == Guid.Empty) throw new ArgumentException("Invalid seller identity.");

            var sellerOrder = await _orderRepository.GetSellerOrderWithDetailsAsync(sellerOrderId);
            if (sellerOrder == null)
                throw new KeyNotFoundException("Seller order not found.");

            EnsureSellerOwnership(sellerOrder, sellerId);

            if (!string.Equals(sellerOrder.Storefront.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unapproved sellers cannot accept orders.");

            if (sellerOrder.PaymentMethod == PaymentMethod.Online &&
                sellerOrder.Status == SellerOrderStatus.AwaitingPayment)
                throw new InvalidOperationException("Online orders must be paid before seller acceptance.");

            if (sellerOrder.Status != SellerOrderStatus.Pending)
                throw new InvalidOperationException("This order cannot be accepted.");

            await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.UtcNow;
                var oldStatus = sellerOrder.Status;

                sellerOrder.Status = SellerOrderStatus.Accepted;
                sellerOrder.AcceptedAt = now;

                var (edd, handIn) = OrderDomainHelper.CalculateDeliveryDates(now, sellerOrder.PrepDays, sellerOrder.Hub);
                sellerOrder.EstimatedDeliveryDate = edd;
                sellerOrder.HandInDate = handIn;

                _orderStatusHistoryRepository.Add(new OrderStatusHistory
                {
                    SellerOrderId = sellerOrder.Id,
                    FromStatus = oldStatus.ToString(),
                    ToStatus = SellerOrderStatus.Accepted.ToString(),
                    ChangedByUserId = sellerId,
                    Reason = "Seller accepted the order.",
                    At = now
                });

                // The seller's earning is recorded with the platform commission deducted.
                // COD cash is collected on delivery, so the earning stays Pending.
                var gross = sellerOrder.Subtotal + sellerOrder.DeliveryFee;
                await _earningsService.CreateSellerEarningAsync(
                    sellerOrder.StorefrontId,
                    sellerOrder.Id,
                    sellerOrder.OrderItems.FirstOrDefault()?.Id ?? 0,
                    gross,
                    sellerOrder.CommissionRate,
                    sellerOrder.CommissionAmount,
                    gross - sellerOrder.CommissionAmount);

                OrderDomainHelper.RecalculateParentOrder(sellerOrder.ParentOrder);
                await _orderRepository.SaveChangesAsync();
            });
        }

        public async Task RejectOrderAsync(int sellerOrderId, Guid sellerId, string? reason = null)
        {
            if (sellerOrderId <= 0) throw new ArgumentException("Invalid seller order.");
            if (sellerId == Guid.Empty) throw new ArgumentException("Invalid seller identity.");

            var sellerOrder = await _orderRepository.GetSellerOrderWithDetailsAsync(sellerOrderId);
            if (sellerOrder == null)
                throw new KeyNotFoundException("Seller order not found.");

            EnsureSellerOwnership(sellerOrder, sellerId);

            if (sellerOrder.Status != SellerOrderStatus.Pending)
                throw new InvalidOperationException("Only pending orders can be rejected.");

            await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.UtcNow;
                var productIds = sellerOrder.OrderItems
                    .Where(oi => oi.ProductId.HasValue)
                    .Select(oi => oi.ProductId!.Value)
                    .ToList();

                var products = (await _orderRepository.GetProductsByIdsAsync(productIds))
                    .ToDictionary(p => p.Id);

                foreach (var item in sellerOrder.OrderItems)
                {
                    if (item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var product))
                        product.Stock += item.Quantity;
                }

                sellerOrder.Status = SellerOrderStatus.Cancelled;

                _orderStatusHistoryRepository.Add(new OrderStatusHistory
                {
                    SellerOrderId = sellerOrder.Id,
                    FromStatus = SellerOrderStatus.Pending.ToString(),
                    ToStatus = SellerOrderStatus.Cancelled.ToString(),
                    ChangedByUserId = sellerId,
                    Reason = string.IsNullOrWhiteSpace(reason) ? "Seller rejected the order." : reason.Trim(),
                    At = now
                });

                OrderDomainHelper.RecalculateParentOrder(sellerOrder.ParentOrder);
                await _orderRepository.SaveChangesAsync();
            });
        }

        public async Task UpdateStatusAsync(
            int sellerOrderId,
            Guid sellerId,
            SellerOrderStatus newStatus,
            string? reason = null)
        {
            if (sellerOrderId <= 0) throw new ArgumentException("Invalid seller order.");
            if (sellerId == Guid.Empty) throw new ArgumentException("Invalid seller identity.");
            if (!Enum.IsDefined(typeof(SellerOrderStatus), newStatus))
                throw new ArgumentException("Invalid order status.");

            var sellerOrder = await _orderRepository.GetSellerOrderWithDetailsAsync(sellerOrderId);
            if (sellerOrder == null)
                throw new KeyNotFoundException("Seller order not found.");

            EnsureSellerOwnership(sellerOrder, sellerId);

            if (!IsValidSellerTransition(sellerOrder.Status, newStatus))
                throw new InvalidOperationException("Invalid order status transition for seller.");

            if (newStatus == SellerOrderStatus.InboundToHub &&
                await _orderRepository.HasActiveCancellationRequestAsync(sellerOrderId))
                throw new InvalidOperationException("Cannot mark order Sent to Hub while a cancellation request is active.");

            await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                var oldStatus = sellerOrder.Status;
                sellerOrder.Status = newStatus;

                _orderStatusHistoryRepository.Add(new OrderStatusHistory
                {
                    SellerOrderId = sellerOrder.Id,
                    FromStatus = oldStatus.ToString(),
                    ToStatus = newStatus.ToString(),
                    ChangedByUserId = sellerId,
                    Reason = string.IsNullOrWhiteSpace(reason) ? $"Status updated to {newStatus}." : reason.Trim(),
                    At = DateTime.UtcNow
                });

                OrderDomainHelper.RecalculateParentOrder(sellerOrder.ParentOrder);
                await _orderRepository.SaveChangesAsync();
            });
        }

        public async Task UpdateFulfillmentInfoAsync(
            int sellerOrderId,
            Guid sellerId,
            string? sellerCourierName,
            string? sellerTrackingRef)
        {
            if (sellerOrderId <= 0) throw new ArgumentException("Invalid seller order.");
            if (sellerId == Guid.Empty) throw new ArgumentException("Invalid seller identity.");

            var sellerOrder = await _orderRepository.GetSellerOrderWithDetailsAsync(sellerOrderId);
            if (sellerOrder == null)
                throw new KeyNotFoundException("Seller order not found.");

            EnsureSellerOwnership(sellerOrder, sellerId);

            if (sellerOrder.Status != SellerOrderStatus.Processing &&
                sellerOrder.Status != SellerOrderStatus.InboundToHub)
                throw new InvalidOperationException("Fulfillment information cannot be updated at this stage.");

            var courier = string.IsNullOrWhiteSpace(sellerCourierName) ? null : sellerCourierName.Trim();
            var tracking = string.IsNullOrWhiteSpace(sellerTrackingRef) ? null : sellerTrackingRef.Trim();

            if (courier?.Length > 100)
                throw new ArgumentException("Courier name cannot exceed 100 characters.");

            if (tracking?.Length > 100)
                throw new ArgumentException("Tracking reference cannot exceed 100 characters.");

            sellerOrder.SellerCourierName = courier;
            sellerOrder.SellerTrackingRef = tracking;

            await _orderRepository.SaveChangesAsync();
        }

        public async Task<IReadOnlyList<SellerOrderDto>> GetSellerOrdersAsync(Guid sellerId)
        {
            if (sellerId == Guid.Empty) return Array.Empty<SellerOrderDto>();

            var orders = await _orderRepository.GetSellerOrdersBySellerUserIdAsync(sellerId);
            return orders.Select(o => OrderDomainHelper.MapToSellerOrderDto(o)).ToList();
        }

        public async Task<SellerOrderDto?> GetSellerOrderByIdAsync(int sellerOrderId, Guid sellerId)
        {
            if (sellerOrderId <= 0 || sellerId == Guid.Empty) return null;

            var sellerOrder = await _orderRepository.GetSellerOrderWithDetailsAsync(sellerOrderId);
            if (sellerOrder == null || sellerOrder.Storefront.SellerUserId != sellerId ||
                sellerOrder.Status == SellerOrderStatus.AwaitingPayment)
                return null;

            var histories = await _orderRepository.GetOrderStatusHistoriesBySellerOrderIdsAsync(new[] { sellerOrderId });
            var cancellations = await _orderRepository.GetCancellationRequestsBySellerOrderIdsAsync(new[] { sellerOrderId });

            return OrderDomainHelper.MapToSellerOrderDto(sellerOrder, histories, cancellations);
        }

        private static void EnsureSellerOwnership(SellerOrder sellerOrder, Guid sellerId)
        {
            if (sellerOrder.Storefront == null || sellerOrder.Storefront.SellerUserId != sellerId)
                throw new UnauthorizedAccessException("You do not own this seller order.");
        }

        private static bool IsValidSellerTransition(SellerOrderStatus currentStatus, SellerOrderStatus newStatus)
        {
            return (currentStatus, newStatus) switch
            {
                (SellerOrderStatus.Accepted, SellerOrderStatus.Processing) => true,
                (SellerOrderStatus.Processing, SellerOrderStatus.InboundToHub) => true,
                _ => false
            };
        }
    }
}
