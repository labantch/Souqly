
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Souqly.Business.Services.Cart___Orders
{
    public class OrderService : IOrderService
    {
        private readonly ICartRepository _cartRepository;

        private readonly IGenericRepository<ParentOrder, int>
            _parentOrderRepository;

        private readonly IGenericRepository<SellerOrder, int>
            _sellerOrderRepository;

        private readonly IGenericRepository<IdempotencyKey, Guid>
            _idempotencyKeyRepository;

        private readonly IGenericRepository<OrderStatusHistory, int>
            _orderStatusHistoryRepository;

        public OrderService(
            ICartRepository cartRepository,
            IGenericRepository<ParentOrder, int> parentOrderRepository,
            IGenericRepository<SellerOrder, int> sellerOrderRepository,
            IGenericRepository<IdempotencyKey, Guid> idempotencyKeyRepository,
            IGenericRepository<OrderStatusHistory, int> orderStatusHistoryRepository)
        {
            _cartRepository = cartRepository;
            _parentOrderRepository = parentOrderRepository;
            _sellerOrderRepository = sellerOrderRepository;
            _idempotencyKeyRepository = idempotencyKeyRepository;
            _orderStatusHistoryRepository = orderStatusHistoryRepository;
        }

        public async Task<int> CreateOrderAsync(
                Guid userId,
                Guid idempotencyKey,
                PaymentMethod paymentMethod,
                int hubId,
                decimal deliveryFee,
                decimal commissionRate,
                decimal depositAmount)
        {
            if (idempotencyKey == Guid.Empty)
                throw new ArgumentException("Invalid idempotency key.");

            if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
                throw new ArgumentException("Invalid payment method.");

            if (hubId <= 0)
                throw new ArgumentException("Invalid hub.");

            if (deliveryFee < 0)
                throw new ArgumentException("Invalid delivery fee.");

            if (commissionRate < 0 || commissionRate > 1)
                throw new ArgumentException("Invalid commission rate.");

            if (depositAmount < 0)
                throw new ArgumentException("Invalid deposit amount.");

            if (paymentMethod == PaymentMethod.Online && depositAmount != 0)
                throw new InvalidOperationException("Online payment does not require a COD deposit.");

            var existingKey =
                await _idempotencyKeyRepository.GetByIdAsync(idempotencyKey);

            if (existingKey != null)
            {
                var existingOrder =
                    await _parentOrderRepository.GetByIdAsync(
                        existingKey.ParentOrderId);

                if (existingOrder == null || existingOrder.CustomerId != userId)
                    throw new InvalidOperationException("Invalid checkout request.");

                return existingOrder.Id;
            }

            var cartItems = await _cartRepository.GetCartItemsByUserIdAsync(userId);

            if (cartItems == null || !cartItems.Any())
                throw new InvalidOperationException("Your cart is empty.");

            var parentOrder = new ParentOrder
            {
                CustomerId = userId,

                Reference = GenerateReference("SOQ"),

                CreatedAt = DateTime.UtcNow
            };

            _parentOrderRepository.Add(parentOrder);

            await _parentOrderRepository.SaveAsync();

            var idempotencyRecord = new IdempotencyKey
            {
                Key = idempotencyKey,
                ParentOrderId = parentOrder.Id,
                CreatedAt = DateTime.UtcNow
            };

            _idempotencyKeyRepository.Add(idempotencyRecord);

            var groups = cartItems.GroupBy(
                c => c.Product.StorefrontId);

            decimal grandTotal = 0m;

            var sellerOrders = new System.Collections.Generic.List<SellerOrder>();

            foreach (var group in groups)
            {
                var subtotal = group.Sum(
                    c => c.Product.Price * c.Quantity);

                if (paymentMethod == PaymentMethod.COD && depositAmount > subtotal + deliveryFee)
                {
                    throw new InvalidOperationException("Invalid deposit amount.");
                }

                var commissionBasis = subtotal + deliveryFee;

                var commissionAmount = Math.Round(
                    commissionBasis * commissionRate,
                    2,
                    MidpointRounding.AwayFromZero);

                var sellerOrder = new SellerOrder
                {
                    ParentOrderId = parentOrder.Id,

                    StorefrontId = group.Key,

                    Reference = GenerateReference("SLO"),

                    Status = paymentMethod == PaymentMethod.Online ? SellerOrderStatus.AwaitingPayment : SellerOrderStatus.Pending,

                    PaymentMethod = paymentMethod,

                    PaymentExpiresAt = paymentMethod == PaymentMethod.Online ? DateTime.UtcNow.AddMinutes(30) : null,

                    Subtotal = subtotal,

                    DeliveryFee = deliveryFee,

                    CommissionRate = commissionRate,

                    CommissionBasis = commissionBasis,

                    CommissionAmount = commissionAmount,

                    DepositAmount = paymentMethod == PaymentMethod.COD ? depositAmount : 0m,

                    CodBalance = paymentMethod == PaymentMethod.COD ? subtotal + deliveryFee - depositAmount : 0m,

                    HubId = hubId,

                    PrepDays = group.Max(
                        c => c.Product.PrepDays)
                };

                var orderItems = group.Select(c => new OrderItem
                {
                    ProductId = c.ProductId,

                    Quantity = c.Quantity,

                    UnitPriceSnapshot = c.Product.Price,

                    ProductNameSnapshot = c.Product.NameEn,

                    PrepDaysSnapshot = c.Product.PrepDays

                }).ToList();

                sellerOrder.OrderItems = orderItems;

                _sellerOrderRepository.Add(sellerOrder);

                sellerOrders.Add(sellerOrder);

                grandTotal += subtotal + deliveryFee;
            }

            parentOrder.GrandTotal = grandTotal;

            _parentOrderRepository.Update(parentOrder);

            await _sellerOrderRepository.SaveAsync();

            foreach (var sellerOrder in sellerOrders)
            {
                var statusHistory = new OrderStatusHistory
                {
                    SellerOrderId = sellerOrder.Id,

                    FromStatus = "Created",

                    ToStatus = sellerOrder.Status.ToString(),

                    ChangedByUserId = userId,

                    Reason = "Order created",

                    At = DateTime.UtcNow
                };

                _orderStatusHistoryRepository.Add(statusHistory);
            }

            await _orderStatusHistoryRepository.SaveAsync();

            await _idempotencyKeyRepository.SaveAsync();

            await _parentOrderRepository.SaveAsync();

            return parentOrder.Id;
        }

        private static string GenerateReference(string prefix)
        {
            return $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-" +
                   $"{Guid.NewGuid().ToString("N")[..5].ToUpper()}";
        }
    }
}
