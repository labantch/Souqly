using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Cart___Orders
{
    public class OrderService : IOrderService
    {
        private readonly ICartRepository _cartRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IGenericRepository<ParentOrder, int> _parentOrderRepository;
        private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
        private readonly IGenericRepository<IdempotencyKey, Guid> _idempotencyKeyRepository;
        private readonly IGenericRepository<OrderStatusHistory, int> _orderStatusHistoryRepository;
        private readonly INotificationService _notifications;

        public OrderService(
            ICartRepository cartRepository,
            IOrderRepository orderRepository,
            IGenericRepository<ParentOrder, int> parentOrderRepository,
            IGenericRepository<SellerOrder, int> sellerOrderRepository,
            IGenericRepository<IdempotencyKey, Guid> idempotencyKeyRepository,
            IGenericRepository<OrderStatusHistory, int> orderStatusHistoryRepository,
            INotificationService notifications)
        {
            _cartRepository = cartRepository;
            _orderRepository = orderRepository;
            _parentOrderRepository = parentOrderRepository;
            _sellerOrderRepository = sellerOrderRepository;
            _idempotencyKeyRepository = idempotencyKeyRepository;
            _orderStatusHistoryRepository = orderStatusHistoryRepository;
            _notifications = notifications;
        }

        public Task<int> CreateOrderAsync(Guid userId, CreateOrderDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            if (!Guid.TryParse(dto.IdempotencyKey, out var idempotencyKey))
                throw new ArgumentException("Invalid idempotency key.");

            return CreateOrderAsync(
                userId,
                idempotencyKey,
                dto.PaymentMethod,
                dto.HubId,
                dto.DeliveryFee,
                dto.CommissionRate,
                dto.DepositAmount,
                dto.ContactName,
                dto.ContactPhone,
                dto.ShippingAddress);
        }

        public async Task<int> CreateOrderAsync(
            Guid userId,
            Guid idempotencyKey,
            PaymentMethod paymentMethod,
            int hubId,
            decimal deliveryFee,
            decimal commissionRate,
            decimal depositAmount,
            string contactName = "Customer",
            string contactPhone = "01000000000",
            string shippingAddress = "N/A")
        {
            if (userId == Guid.Empty)
                throw new ArgumentException("Invalid customer identity.");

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

            if (string.IsNullOrWhiteSpace(contactName))
                throw new ArgumentException("Contact name is required.");

            if (string.IsNullOrWhiteSpace(contactPhone))
                throw new ArgumentException("Contact phone is required.");

            if (string.IsNullOrWhiteSpace(shippingAddress))
                throw new ArgumentException("Shipping address is required.");

            var existingKey = await _idempotencyKeyRepository.GetByIdAsync(idempotencyKey);
            if (existingKey != null)
            {
                var existingOrder = await _parentOrderRepository.GetByIdAsync(existingKey.ParentOrderId);
                if (existingOrder == null || existingOrder.CustomerId != userId)
                    throw new InvalidOperationException("Invalid checkout request.");

                return existingOrder.Id;
            }

            var hub = await _orderRepository.GetActiveHubWithDetailsAsync(hubId);
            if (hub == null)
                throw new InvalidOperationException("Selected hub is not active or does not exist.");

            var cartItems = (await _cartRepository.GetCartItemsByUserIdAsync(userId)).ToList();
            if (cartItems.Count == 0)
                throw new InvalidOperationException("Your cart is empty.");

            foreach (var item in cartItems)
            {
                if (item.Product == null || item.Product.IsDeleted || item.Product.IsHidden ||
                    item.Product.Status != ProductStatus.Approved)
                    throw new InvalidOperationException($"Product '{item.Product?.NameEn ?? item.ProductId.ToString()}' is not available.");

                if (item.Product.Storefront == null || item.Product.Storefront.IsDeleted ||
                    !string.Equals(item.Product.Storefront.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("One or more seller storefronts are currently unavailable.");

                if (item.Quantity <= 0 || item.Product.Stock < item.Quantity)
                    throw new InvalidOperationException($"Insufficient stock for '{item.Product.NameEn ?? item.Product.NameAr ?? $"Product #{item.ProductId}"}'.");
            }

            var groups = cartItems.GroupBy(c => c.Product.StorefrontId).ToList();
            var totalOrderAmount = groups.Sum(g => g.Sum(c => c.Product.Price * c.Quantity) + deliveryFee);

            if (paymentMethod == PaymentMethod.COD && depositAmount > totalOrderAmount)
                throw new InvalidOperationException("Deposit amount cannot exceed the total order amount.");

            var sellerUserIds = new HashSet<Guid>();
            var orderReference = string.Empty;

            var orderId = await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.UtcNow;
                var parentOrder = new ParentOrder
                {
                    CustomerId = userId,
                    Reference = OrderDomainHelper.GenerateReference("SOQ"),
                    Status = ParentOrderStatus.Open,
                    CreatedAt = now,
                    ContactName = contactName.Trim(),
                    ContactPhone = contactPhone.Trim(),
                    ShippingAddress = shippingAddress.Trim()
                };

                orderReference = parentOrder.Reference;

                _parentOrderRepository.Add(parentOrder);
                await _orderRepository.SaveChangesAsync();

                _idempotencyKeyRepository.Add(new IdempotencyKey
                {
                    Key = idempotencyKey,
                    ParentOrderId = parentOrder.Id,
                    CreatedAt = now
                });

                decimal grandTotal = 0m;
                decimal remainingDeposit = paymentMethod == PaymentMethod.COD ? depositAmount : 0m;
                var sellerOrders = new List<SellerOrder>();

                for (int i = 0; i < groups.Count; i++)
                {
                    var group = groups[i];
                    var subtotal = group.Sum(c => c.Product.Price * c.Quantity);
                    var sellerOrderTotal = subtotal + deliveryFee;

                    var sellerUserId = group.First().Product.Storefront?.SellerUserId;
                    if (sellerUserId is { } sellerId && sellerId != Guid.Empty)
                        sellerUserIds.Add(sellerId);

                    decimal sellerDeposit = 0m;
                    if (paymentMethod == PaymentMethod.COD)
                    {
                        if (i == groups.Count - 1)
                        {
                            sellerDeposit = Math.Min(remainingDeposit, sellerOrderTotal);
                        }
                        else if (totalOrderAmount > 0 && depositAmount > 0)
                        {
                            sellerDeposit = Math.Round(
                                depositAmount * (sellerOrderTotal / totalOrderAmount),
                                2,
                                MidpointRounding.AwayFromZero);
                            sellerDeposit = Math.Min(sellerDeposit, remainingDeposit);
                            sellerDeposit = Math.Min(sellerDeposit, sellerOrderTotal);
                        }

                        remainingDeposit -= sellerDeposit;
                    }

                    var prepDays = group.Max(c => Math.Max(1, c.Product.PrepDays));
                    var (estimatedDeliveryDate, _) = OrderDomainHelper.CalculateDeliveryDates(now, prepDays, hub);
                    var commissionBasis = subtotal + deliveryFee;
                    var commissionAmount = Math.Round(
                        commissionBasis * commissionRate,
                        2,
                        MidpointRounding.AwayFromZero);

                    var sellerOrder = new SellerOrder
                    {
                        ParentOrderId = parentOrder.Id,
                        StorefrontId = group.Key,
                        Reference = OrderDomainHelper.GenerateReference("SLO"),
                        Status = paymentMethod == PaymentMethod.Online
                            ? SellerOrderStatus.AwaitingPayment
                            : SellerOrderStatus.Pending,
                        PaymentMethod = paymentMethod,
                        PaymentExpiresAt = paymentMethod == PaymentMethod.Online
                            ? now.AddMinutes(30)
                            : null,
                        Subtotal = subtotal,
                        DeliveryFee = deliveryFee,
                        CommissionRate = commissionRate,
                        CommissionBasis = commissionBasis,
                        CommissionAmount = commissionAmount,
                        DepositAmount = sellerDeposit,
                        CodBalance = paymentMethod == PaymentMethod.COD ? sellerOrderTotal - sellerDeposit : 0m,
                        HubId = hubId,
                        PrepDays = prepDays,
                        EstimatedDeliveryDate = estimatedDeliveryDate
                    };

                    foreach (var cartItem in group)
                    {
                        cartItem.Product.Stock -= cartItem.Quantity;
                        sellerOrder.OrderItems.Add(new OrderItem
                        {
                            ProductId = cartItem.ProductId,
                            Quantity = cartItem.Quantity,
                            UnitPriceSnapshot = cartItem.Product.Price,
                            ProductNameSnapshot = cartItem.Product.NameEn ?? cartItem.Product.NameAr ?? $"Product #{cartItem.ProductId}",
                            PrepDaysSnapshot = cartItem.Product.PrepDays
                        });
                    }

                    _sellerOrderRepository.Add(sellerOrder);
                    sellerOrders.Add(sellerOrder);
                    grandTotal += sellerOrderTotal;
                }

                parentOrder.GrandTotal = grandTotal;
                parentOrder.EstimatedDeliveryDate = sellerOrders
                    .Where(s => s.EstimatedDeliveryDate.HasValue)
                    .Max(s => s.EstimatedDeliveryDate);

                await _orderRepository.SaveChangesAsync();

                foreach (var sellerOrder in sellerOrders)
                {
                    _orderStatusHistoryRepository.Add(new OrderStatusHistory
                    {
                        SellerOrderId = sellerOrder.Id,
                        FromStatus = "Created",
                        ToStatus = sellerOrder.Status.ToString(),
                        ChangedByUserId = userId,
                        Reason = "Order created",
                        At = now
                    });
                }

                if (paymentMethod == PaymentMethod.COD)
                {
                    await _cartRepository.DeleteCartItemsByUserIdAsync(userId);
                }

                await _orderRepository.SaveChangesAsync();
                return parentOrder.Id;
            });

            // Notifications are best-effort: they must never fail a placed order.
            foreach (var sellerId in sellerUserIds)
            {
                try
                {
                    await _notifications.CreateAsync(
                        sellerId,
                        "New order received | طلب جديد",
                        $"A new order ({orderReference}) is waiting in your workshop. | يوجد طلب جديد ({orderReference}) في ورشتك.",
                        "Order",
                        "/seller/orders");
                }
                catch
                {
                    // Ignore notification failures.
                }
            }

            return orderId;
        }

        public async Task ConfirmOnlinePaymentAsync(int parentOrderId, Guid userId)
        {
            if (parentOrderId <= 0) throw new ArgumentException("Invalid order.");
            if (userId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            var parentOrder = await _orderRepository.GetParentOrderWithDetailsAsync(parentOrderId);
            if (parentOrder == null || parentOrder.CustomerId != userId)
                throw new KeyNotFoundException("Order not found.");

            var awaitingOrders = parentOrder.SellerOrders
                .Where(so => so.Status == SellerOrderStatus.AwaitingPayment)
                .ToList();

            if (awaitingOrders.Count == 0)
            {
                if (parentOrder.SellerOrders.Any(so => so.Status == SellerOrderStatus.Pending && so.PaymentMethod == PaymentMethod.Online))
                    return;

                throw new InvalidOperationException("This order is not awaiting online payment.");
            }

            var now = DateTime.UtcNow;
            var hasExpired = awaitingOrders.Any(so => so.PaymentExpiresAt.HasValue && so.PaymentExpiresAt.Value <= now);

            if (hasExpired)
            {
                await ExpireSingleOrderAsync(parentOrder, now, userId);
                throw new InvalidOperationException("The 30-minute payment window has expired.");
            }

            await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                foreach (var so in awaitingOrders)
                {
                    so.Status = SellerOrderStatus.Pending;
                    so.PaymentExpiresAt = null;
                    _orderStatusHistoryRepository.Add(new OrderStatusHistory
                    {
                        SellerOrderId = so.Id,
                        FromStatus = SellerOrderStatus.AwaitingPayment.ToString(),
                        ToStatus = SellerOrderStatus.Pending.ToString(),
                        ChangedByUserId = userId,
                        Reason = "Online payment confirmed.",
                        At = now
                    });
                }

                OrderDomainHelper.RecalculateParentOrder(parentOrder);
                await _cartRepository.DeleteCartItemsByUserIdAsync(userId);
                await _orderRepository.SaveChangesAsync();
            });
        }

        public async Task<int> ExpireAwaitingPaymentOrdersAsync()
        {
            var now = DateTime.UtcNow;
            var expiredParents = await _orderRepository.GetExpiredAwaitingPaymentOrdersAsync(now);
            int count = 0;

            foreach (var parentOrder in expiredParents)
            {
                await ExpireSingleOrderAsync(parentOrder, now, null);
                count++;
            }

            return count;
        }

        public async Task CustomerCancelPendingSellerOrderAsync(int sellerOrderId, Guid customerId, string? reason = null)
        {
            if (sellerOrderId <= 0) throw new ArgumentException("Invalid seller order.");
            if (customerId == Guid.Empty) throw new ArgumentException("Invalid customer.");

            var sellerOrder = await _orderRepository.GetSellerOrderWithDetailsAsync(sellerOrderId);
            if (sellerOrder == null)
                throw new KeyNotFoundException("Seller order not found.");

            if (sellerOrder.ParentOrder.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this order.");

            if (sellerOrder.Status != SellerOrderStatus.Pending)
                throw new InvalidOperationException("One-click cancellation is only available before seller acceptance.");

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
                    ChangedByUserId = customerId,
                    Reason = string.IsNullOrWhiteSpace(reason) ? "Customer cancelled before seller acceptance." : reason.Trim(),
                    At = now
                });

                OrderDomainHelper.RecalculateParentOrder(sellerOrder.ParentOrder);
                await _orderRepository.SaveChangesAsync();
            });
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int parentOrderId, Guid customerId)
        {
            if (parentOrderId <= 0 || customerId == Guid.Empty) return null;

            var parentOrder = await _orderRepository.GetParentOrderWithDetailsAsync(parentOrderId);
            if (parentOrder == null || parentOrder.CustomerId != customerId)
                return null;

            var sellerOrderIds = parentOrder.SellerOrders.Select(so => so.Id).ToList();
            var histories = (await _orderRepository.GetOrderStatusHistoriesBySellerOrderIdsAsync(sellerOrderIds))
                .GroupBy(h => h.SellerOrderId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var cancellations = (await _orderRepository.GetCancellationRequestsBySellerOrderIdsAsync(sellerOrderIds))
                .GroupBy(c => c.SellerOrderId)
                .ToDictionary(g => g.Key, g => g.ToList());

            return OrderDomainHelper.MapToOrderDto(parentOrder, histories, cancellations);
        }

        public async Task<IReadOnlyList<OrderDto>> GetCustomerOrdersAsync(Guid customerId)
        {
            if (customerId == Guid.Empty) return Array.Empty<OrderDto>();

            var orders = await _orderRepository.GetCustomerParentOrdersAsync(customerId);
            return orders.Select(o => OrderDomainHelper.MapToOrderDto(o)).ToList();
        }

        public async Task<IReadOnlyList<OrderDto>> GetAllOrdersAsync()
        {
            var orders = await _orderRepository.GetAllParentOrdersAsync();
            return orders.Select(o => OrderDomainHelper.MapToOrderDto(o)).ToList();
        }

        private async Task ExpireSingleOrderAsync(ParentOrder parentOrder, DateTime now, Guid? actorUserId)
        {
            await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                var awaitingOrders = parentOrder.SellerOrders
                    .Where(so => so.Status == SellerOrderStatus.AwaitingPayment)
                    .ToList();

                var productIds = awaitingOrders
                    .SelectMany(so => so.OrderItems)
                    .Where(oi => oi.ProductId.HasValue)
                    .Select(oi => oi.ProductId!.Value)
                    .ToList();

                var products = (await _orderRepository.GetProductsByIdsAsync(productIds))
                    .ToDictionary(p => p.Id);

                foreach (var so in awaitingOrders)
                {
                    foreach (var item in so.OrderItems)
                    {
                        if (item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var product))
                            product.Stock += item.Quantity;
                    }

                    so.Status = SellerOrderStatus.Cancelled;
                    _orderStatusHistoryRepository.Add(new OrderStatusHistory
                    {
                        SellerOrderId = so.Id,
                        FromStatus = SellerOrderStatus.AwaitingPayment.ToString(),
                        ToStatus = SellerOrderStatus.Cancelled.ToString(),
                        ChangedByUserId = actorUserId,
                        Reason = "Payment expired after 30 minutes.",
                        At = now
                    });
                }

                OrderDomainHelper.RecalculateParentOrder(parentOrder);
                await _orderRepository.SaveChangesAsync();
            });
        }
    }
}
