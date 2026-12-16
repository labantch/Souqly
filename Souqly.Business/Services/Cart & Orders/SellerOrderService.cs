
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;
using System;
using System.Threading.Tasks;

namespace Souqly.Business.Services.Cart___Orders
{
    public class SellerOrderService : ISellerOrderService
    {
        private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
        private readonly IGenericRepository<OrderStatusHistory, int> _orderStatusHistoryRepository;

        public SellerOrderService(
            IGenericRepository<SellerOrder, int> sellerOrderRepository,
            IGenericRepository<OrderStatusHistory, int> orderStatusHistoryRepository)
        {
            _sellerOrderRepository = sellerOrderRepository;
            _orderStatusHistoryRepository = orderStatusHistoryRepository;
        }

        public async Task AcceptOrderAsync(int sellerOrderId, Guid sellerId)
        {
            var sellerOrder = await _sellerOrderRepository.GetByIdAsync(sellerOrderId);

            if (sellerOrder == null)
                throw new InvalidOperationException("Seller order not found.");


            if (sellerOrder.Status != SellerOrderStatus.Pending)
                throw new InvalidOperationException("This order cannot be accepted.");

            var oldStatus = sellerOrder.Status;

            sellerOrder.Status = SellerOrderStatus.Accepted;

            sellerOrder.AcceptedAt = DateTime.UtcNow;

            _sellerOrderRepository.Update(sellerOrder);

            _orderStatusHistoryRepository.Add(new OrderStatusHistory
            {
                SellerOrderId = sellerOrder.Id,
                FromStatus = oldStatus.ToString(),
                ToStatus = sellerOrder.Status.ToString(),
                ChangedByUserId = sellerId,
                Reason = "Seller accepted the order.",
                At = DateTime.UtcNow
            });

            await _sellerOrderRepository.SaveAsync();
        }

        public async Task UpdateStatusAsync(
            int sellerOrderId,
            Guid sellerId,
            SellerOrderStatus newStatus,
            string? reason = null)
        {
            var sellerOrder = await _sellerOrderRepository.GetByIdAsync(sellerOrderId);

            if (sellerOrder == null)
                throw new InvalidOperationException("Seller order not found.");


            if (!Enum.IsDefined(typeof(SellerOrderStatus), newStatus))
                throw new ArgumentException("Invalid order status.");

            if (!IsValidTransition(sellerOrder.Status, newStatus))
                throw new InvalidOperationException("Invalid order status transition.");

            var oldStatus = sellerOrder.Status;

            sellerOrder.Status = newStatus;

            if (newStatus == SellerOrderStatus.Completed)
                sellerOrder.CompletedAt = DateTime.UtcNow;

            _sellerOrderRepository.Update(sellerOrder);

            _orderStatusHistoryRepository.Add(new OrderStatusHistory
            {
                SellerOrderId = sellerOrder.Id,
                FromStatus = oldStatus.ToString(),
                ToStatus = newStatus.ToString(),
                ChangedByUserId = sellerId,
                Reason = reason,
                At = DateTime.UtcNow
            });

            await _sellerOrderRepository.SaveAsync();
        }

        public async Task UpdateFulfillmentInfoAsync(
            int sellerOrderId,
            Guid sellerId,
            string? sellerCourierName,
            string? sellerTrackingRef)
        {
            var sellerOrder = await _sellerOrderRepository.GetByIdAsync(sellerOrderId);

            if (sellerOrder == null)
                throw new InvalidOperationException("Seller order not found.");


            if (sellerOrder.Status != SellerOrderStatus.Processing &&
                sellerOrder.Status != SellerOrderStatus.InboundToHub)
                throw new InvalidOperationException("Fulfillment information cannot be updated at this stage.");

            sellerOrder.SellerCourierName = sellerCourierName;
            sellerOrder.SellerTrackingRef = sellerTrackingRef;

            _sellerOrderRepository.Update(sellerOrder);

            await _sellerOrderRepository.SaveAsync();
        }

        private static bool IsValidTransition(
            SellerOrderStatus currentStatus,
            SellerOrderStatus newStatus)
        {
            return (currentStatus, newStatus) switch
            {
                (SellerOrderStatus.Accepted, SellerOrderStatus.Processing) => true,

                (SellerOrderStatus.Processing, SellerOrderStatus.InboundToHub) => true,

                (SellerOrderStatus.InboundToHub, SellerOrderStatus.AtHub) => true,

                (SellerOrderStatus.AtHub, SellerOrderStatus.Shipped) => true,

                (SellerOrderStatus.Shipped, SellerOrderStatus.Completed) => true,

                _ => false
            };
        }
    }
}
