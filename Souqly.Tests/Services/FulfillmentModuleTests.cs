using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Business.Services.Fulfillment;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Identity;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;
using Microsoft.Extensions.Options;
using Souqly.DataAccess.Services.Payments;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Souqly.Tests.Services;

public class FulfillmentModuleTests
{
    private sealed class TestStore
    {
        public int NextId { get; set; } = 1;
        public List<Storefront> Storefronts { get; } = new();
        public List<SellerOrder> SellerOrders { get; } = new();
        public List<OrderItem> OrderItems { get; } = new();
        public List<Payment> Payments { get; } = new();
        public List<Shipment> Shipments { get; } = new();
        public List<ShipmentStatusHistory> ShipmentStatusHistories { get; } = new();
        public List<Refund> Refunds { get; } = new();
        public List<ReturnRequest> ReturnRequests { get; } = new();
        public List<ReturnPhoto> ReturnPhotos { get; } = new();
        public List<Dispute> Disputes { get; } = new();
        public List<SellerEarning> SellerEarnings { get; } = new();
        public List<EarningAdjustment> EarningAdjustments { get; } = new();
        public List<Payout> Payouts { get; } = new();
        public List<PayoutItem> PayoutItems { get; } = new();
        public List<Address> Addresses { get; } = new();
        public List<DeliveryProvider> DeliveryProviders { get; } = new();
        public List<ParentOrder> ParentOrders { get; } = new();
        public HashSet<Guid> AdminUserIds { get; } = new();

        public void SyncLinks()
        {
            foreach (var so in SellerOrders)
            {
                if (so.Id == 0) so.Id = NextId++;
                var parent = ParentOrders.FirstOrDefault(p => p.Id == so.ParentOrderId);
                if (parent != null && !parent.SellerOrders.Contains(so))
                    parent.SellerOrders.Add(so);
                so.Storefront = Storefronts.First(s => s.Id == so.StorefrontId);
            }

            foreach (var p in Payments)
            {
                if (p.Id == 0) p.Id = NextId++;
            }

            foreach (var s in Shipments)
            {
                if (s.Id == 0) s.Id = NextId++;
            }

            foreach (var r in Refunds)
            {
                if (r.Id == 0) r.Id = NextId++;
            }

            foreach (var rr in ReturnRequests)
            {
                if (rr.Id == 0) rr.Id = NextId++;
            }

            foreach (var d in Disputes)
            {
                if (d.Id == 0) d.Id = NextId++;
            }

            foreach (var e in SellerEarnings)
            {
                if (e.Id == 0) e.Id = NextId++;
            }

            foreach (var p in Payouts)
            {
                if (p.Id == 0) p.Id = NextId++;
            }

            foreach (var pi in PayoutItems)
            {
                if (pi.Id == 0) pi.Id = NextId++;
            }
        }
    }

    private sealed class FakeGenericRepository<T, TKey>(TestStore store, IList<T> list) : IGenericRepository<T, TKey>
        where T : class
        where TKey : notnull
    {
        public void Add(T entity) => list.Add(entity);
        public void Delete(T entity) => list.Remove(entity);
        public Task<IEnumerable<T>> GetAllAsync() => Task.FromResult<IEnumerable<T>>(list.ToList());
        public Task<T?> GetByIdAsync(TKey id) => Task.FromResult(list.FirstOrDefault(x => EqualityComparer<TKey>.Default.Equals(GetKey(x), id)));
        public Task SaveAsync() => Task.CompletedTask;
        public void Update(T entity) { }

        private static TKey GetKey(T entity)
        {
            var prop = typeof(T).GetProperty("Id")!;
            return (TKey)prop.GetValue(entity)!;
        }
    }

    private sealed class FakeOrderRepository(TestStore store) : IOrderRepository
    {
        public Task ExecuteInTransactionAsync(Func<Task> action) => action();
        public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action) => action();
        public Task<ParentOrder?> GetParentOrderWithDetailsAsync(int parentOrderId) =>
            Task.FromResult(store.ParentOrders.FirstOrDefault(p => p.Id == parentOrderId));
        public Task<IReadOnlyList<ParentOrder>> GetCustomerParentOrdersAsync(Guid customerId) =>
            Task.FromResult<IReadOnlyList<ParentOrder>>(store.ParentOrders.Where(p => p.CustomerId == customerId).ToList());
        public Task<IReadOnlyList<ParentOrder>> GetAllParentOrdersAsync() =>
            Task.FromResult<IReadOnlyList<ParentOrder>>(store.ParentOrders.ToList());
        public Task<SellerOrder?> GetSellerOrderWithDetailsAsync(int sellerOrderId) =>
            Task.FromResult(store.SellerOrders.FirstOrDefault(s => s.Id == sellerOrderId));
        public Task<IReadOnlyList<SellerOrder>> GetSellerOrdersBySellerUserIdAsync(Guid sellerUserId) =>
            Task.FromResult<IReadOnlyList<SellerOrder>>(store.SellerOrders.ToList());
        public Task<IReadOnlyList<OrderStatusHistory>> GetOrderStatusHistoriesBySellerOrderIdsAsync(IEnumerable<int> ids) =>
            Task.FromResult<IReadOnlyList<OrderStatusHistory>>(Array.Empty<OrderStatusHistory>());
        public Task<IReadOnlyList<CancellationRequest>> GetCancellationRequestsBySellerOrderIdsAsync(IEnumerable<int> ids) =>
            Task.FromResult<IReadOnlyList<CancellationRequest>>(Array.Empty<CancellationRequest>());
        public Task<bool> HasActiveCancellationRequestAsync(int sellerOrderId) => Task.FromResult(false);
        public Task<Hub?> GetActiveHubWithDetailsAsync(int hubId) => Task.FromResult<Hub?>(null);
        public Task<IReadOnlyList<Hub>> GetActiveHubsAsync() => Task.FromResult<IReadOnlyList<Hub>>(Array.Empty<Hub>());
        public Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> ids) =>
            Task.FromResult<IReadOnlyList<Product>>(Array.Empty<Product>());
        public Task<IReadOnlyList<ParentOrder>> GetExpiredAwaitingPaymentOrdersAsync(DateTime utcNow) =>
            Task.FromResult<IReadOnlyList<ParentOrder>>(Array.Empty<ParentOrder>());
        public Task SaveChangesAsync() => Task.CompletedTask;
    }

    private sealed class FakePaymentGateway : IPaymentGateway
    {
        public string? LastCallbackRawBody;
        public string? LastCallbackSignature;
        public PaymentCallbackDto LastCallbackResult = new() { Status = "paid" };
        public bool RefundShouldFail;
        public string LastRefundTransactionId = string.Empty;

        public bool IsConfigured => true;

        public Task<PaymentCheckoutSessionDto> CreateCheckoutSessionAsync(PaymentCheckoutRequestDto request) =>
            Task.FromResult(new PaymentCheckoutSessionDto
            {
                CheckoutUrl = $"https://acceptance.paymob.com/iframe/checkout?token=test-{request.ParentOrderId}",
                PaymobOrderId = $"pm-{request.ParentOrderId}"
            });

        public Task<PaymentCallbackDto> VerifyCallbackAsync(string rawBody, string signature)
        {
            LastCallbackRawBody = rawBody;
            LastCallbackSignature = signature;
            return Task.FromResult(LastCallbackResult);
        }

        public Task<bool> RefundAsync(string transactionId, decimal amount, string? reason = null)
        {
            LastRefundTransactionId = transactionId;
            return Task.FromResult(!RefundShouldFail);
        }

        public Task<string> GetPaymentStatusAsync(string transactionId) =>
            Task.FromResult("paid");
    }

    private sealed class FakeCartRepository : ICartRepository
    {
        public List<CartItem> Items { get; } = new();

        public void Add(CartItem entity) => Items.Add(entity);
        public void Update(CartItem entity) { }
        public void Delete(CartItem entity) => Items.Remove(entity);
        public Task<CartItem?> GetByIdAsync(int id) => Task.FromResult(Items.FirstOrDefault(i => i.Id == id));
        public Task<IEnumerable<CartItem>> GetAllAsync() => Task.FromResult<IEnumerable<CartItem>>(Items);
        public Task SaveAsync() => Task.CompletedTask;
        public Task<CartItem?> GetCartItemAsync(Guid userId, int productId) =>
            Task.FromResult(Items.FirstOrDefault(i => i.UserId == userId && i.ProductId == productId));
        public Task DeleteCartItemsByUserIdAsync(Guid userId)
        {
            Items.RemoveAll(i => i.UserId == userId);
            return Task.CompletedTask;
        }
        public Task<IEnumerable<CartItem>> GetCartItemsByUserIdAsync(Guid userId) =>
            Task.FromResult<IEnumerable<CartItem>>(Items.Where(i => i.UserId == userId));
        public Task<Product?> GetProductWithStorefrontAsync(int productId) => Task.FromResult<Product?>(null);
    }

    private readonly TestStore _store = new();
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Guid _sellerId = Guid.NewGuid();
    private readonly Guid _adminId = Guid.NewGuid();

    public FulfillmentModuleTests()
    {
        _store.AdminUserIds.Add(_adminId);

        _store.Storefronts.Add(new Storefront
        {
            Id = 10,
            SellerUserId = _sellerId,
            NameEn = "Test Store",
            NameAr = "متجر تجريبي",
            Status = "Approved"
        });

        _store.ParentOrders.Add(new ParentOrder
        {
            Id = 1,
            CustomerId = _customerId,
            Reference = "SOQ-001",
            Status = ParentOrderStatus.Open,
            GrandTotal = 120m,
            CreatedAt = DateTime.UtcNow,
            SellerOrders = new List<SellerOrder>()
        });

        _store.SellerOrders.Add(new SellerOrder
        {
            Id = 101,
            ParentOrderId = 1,
            StorefrontId = 10,
            HubId = 1,
            Reference = "SLO-001",
            Status = SellerOrderStatus.AwaitingPayment,
            PaymentMethod = PaymentMethod.Online,
            Subtotal = 100m,
            DeliveryFee = 20m,
            DepositAmount = 0,
            CodBalance = 0,
            CommissionRate = 0.1m,
            CommissionBasis = 120m,
            CommissionAmount = 12m,
            PrepDays = 2,
            Storefront = _store.Storefronts[0],
            OrderItems = new List<OrderItem>()
        });

        _store.Payments.Add(new Payment
        {
            Id = 201,
            ParentOrderId = 1,
            Method = PaymentMethod.Online,
            Amount = 120m,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });

        _store.Shipments.Add(new Shipment
        {
            Id = 301,
            SellerOrderId = 101,
            DeliveryProviderId = 1,
            AddressId = 1,
            TrackingNumber = "TRK123",
            Status = ShipmentStatus.Pending,
            DeliveryFee = 20m,
            CreatedAt = DateTime.UtcNow
        });

        _store.Addresses.Add(new Address { Id = 1, UserId = _customerId });
        _store.DeliveryProviders.Add(new DeliveryProvider { Id = 1, Name = "Test Delivery", IsActive = true });
        _store.Storefronts[0] = _store.Storefronts[0];

        _store.SyncLinks();
    }

    [Fact]
    public async Task PaymentService_CreatePayment_Success()
    {
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var orderRepo = new FakeOrderRepository(_store);
        var gateway = new FakePaymentGateway();

        var service = new PaymentService(paymentRepo, refundRepo, orderRepo, new FakeCartRepository(), gateway);

        var dto = new CreatePaymentDto
        {
            ParentOrderId = 1,
            Method = PaymentMethod.Online,
            Amount = 120m,
            Gateway = "Paymob"
        };

        var result = await service.CreatePaymentAsync(1, _customerId, dto);

        Assert.NotNull(result);
        Assert.Equal(1, result.ParentOrderId);
        Assert.Equal(PaymentMethod.Online, result.Method);
        Assert.Equal(120m, result.Amount);
        Assert.Equal(PaymentStatus.Pending, result.Status);
    }

    [Fact]
    public async Task PaymentService_CreatePayment_InvalidAmount_Throws()
    {
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var orderRepo = new FakeOrderRepository(_store);
        var gateway = new FakePaymentGateway();

        var service = new PaymentService(paymentRepo, refundRepo, orderRepo, new FakeCartRepository(), gateway);

        var dto = new CreatePaymentDto
        {
            ParentOrderId = 1,
            Method = PaymentMethod.Online,
            Amount = -10m,
            Gateway = "Paymob"
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreatePaymentAsync(1, _customerId, dto));
    }

    [Fact]
    public async Task PaymentService_ProcessPaymentCallback_Valid_UpdatesStatus()
    {
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var orderRepo = new FakeOrderRepository(_store);
        var gateway = new FakePaymentGateway();

        var service = new PaymentService(paymentRepo, refundRepo, orderRepo, new FakeCartRepository(), gateway);

        var callback = new PaymentCallbackDto
        {
            TransactionId = "txn-201",
            Status = "paid",
            Amount = 120m,
            Currency = "EGP"
        };

        // Add a payment with matching transaction id
        var payment = new Payment
        {
            Id = 202,
            ParentOrderId = 1,
            Method = PaymentMethod.Online,
            Amount = 120m,
            Status = PaymentStatus.Pending,
            TransactionId = "txn-201",
            CreatedAt = DateTime.UtcNow
        };
        _store.Payments.Add(payment);

        var result = await service.ProcessPaymentCallbackAsync(callback);

        Assert.True(result);
        var updated = _store.Payments.First(p => p.TransactionId == "txn-201");
        Assert.Equal(PaymentStatus.Paid, updated.Status);
        Assert.NotNull(updated.PaidAt);
    }

    [Fact]
    public async Task PaymentService_ProcessPaymentCallback_Duplicate_IsIdempotent()
    {
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var orderRepo = new FakeOrderRepository(_store);
        var gateway = new FakePaymentGateway();

        var service = new PaymentService(paymentRepo, refundRepo, orderRepo, new FakeCartRepository(), gateway);

        var payment = new Payment
        {
            Id = 203,
            ParentOrderId = 1,
            Method = PaymentMethod.Online,
            Amount = 120m,
            Status = PaymentStatus.Paid,
            TransactionId = "txn-dup",
            PaidAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _store.Payments.Add(payment);

        var callback = new PaymentCallbackDto
        {
            TransactionId = "txn-dup",
            Status = "paid",
            Amount = 120m,
            Currency = "EGP"
        };

        var result1 = await service.ProcessPaymentCallbackAsync(callback);
        var result2 = await service.ProcessPaymentCallbackAsync(callback);

        Assert.True(result1);
        Assert.True(result2);
        Assert.Single(_store.Payments.Where(p => p.TransactionId == "txn-dup" && p.Status == PaymentStatus.Paid));
    }

    [Fact]
    public async Task PaymentService_ConfirmSandboxPayment_MarksPaid_ReleasesOrders_AndClearsCart()
    {
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var orderRepo = new FakeOrderRepository(_store);
        var cart = new FakeCartRepository();
        cart.Items.Add(new CartItem { Id = 1, UserId = _customerId, ProductId = 10, Quantity = 1 });

        var service = new PaymentService(paymentRepo, refundRepo, orderRepo, cart, new FakePaymentGateway());

        var result = await service.ConfirmSandboxPaymentAsync(1, _customerId);

        Assert.Equal(PaymentStatus.Paid, result.Status);
        var payment = _store.Payments.Single(p => p.ParentOrderId == 1 && p.Status == PaymentStatus.Paid);
        Assert.NotNull(payment.TransactionId);
        Assert.NotNull(payment.PaidAt);
        Assert.Equal(SellerOrderStatus.Pending, _store.SellerOrders.First(s => s.Id == 101).Status);
        Assert.Empty(cart.Items);

        // A duplicate confirmation must be a safe no-op.
        var again = await service.ConfirmSandboxPaymentAsync(1, _customerId);
        Assert.Equal(PaymentStatus.Paid, again.Status);
        Assert.Single(_store.Payments.Where(p => p.ParentOrderId == 1 && p.Status == PaymentStatus.Paid));
    }

    [Fact]
    public async Task PaymentService_FailSandboxPayment_MarksFailed_AndKeepsOrderAwaiting()
    {
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var orderRepo = new FakeOrderRepository(_store);
        var cart = new FakeCartRepository();
        cart.Items.Add(new CartItem { Id = 1, UserId = _customerId, ProductId = 10, Quantity = 1 });

        var service = new PaymentService(paymentRepo, refundRepo, orderRepo, cart, new FakePaymentGateway());

        var result = await service.FailSandboxPaymentAsync(1, _customerId);

        Assert.NotNull(result);
        Assert.Equal(PaymentStatus.Failed, result!.Status);
        Assert.Equal(SellerOrderStatus.AwaitingPayment, _store.SellerOrders.First(s => s.Id == 101).Status);
        Assert.Single(cart.Items);
    }

    [Fact]
    public async Task ShipmentService_CreateShipment_Success()
    {
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var historyRepo = new FakeGenericRepository<ShipmentStatusHistory, int>(_store, _store.ShipmentStatusHistories);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ShipmentService(shipmentRepo, historyRepo, sellerOrderRepo, orderRepo);

        var dto = new CreateShipmentDto
        {
            SellerOrderId = 101,
            DeliveryProviderId = 1,
            AddressId = 1,
            TrackingNumber = "TRK-NEW",
            DeliveryFee = 25m,
            RecipientName = "John Doe"
        };

        var result = await service.CreateShipmentAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("TRK-NEW", result.TrackingNumber);
        Assert.Equal(ShipmentStatus.Pending, result.Status);
        Assert.Single(_store.ShipmentStatusHistories);
    }

    [Fact]
    public async Task ShipmentService_CreateShipment_DuplicateTracking_Throws()
    {
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var historyRepo = new FakeGenericRepository<ShipmentStatusHistory, int>(_store, _store.ShipmentStatusHistories);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ShipmentService(shipmentRepo, historyRepo, sellerOrderRepo, orderRepo);

        var dto = new CreateShipmentDto
        {
            SellerOrderId = 101,
            DeliveryProviderId = 1,
            AddressId = 1,
            TrackingNumber = "TRK123",
            DeliveryFee = 25m
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateShipmentAsync(dto));
    }

    [Fact]
    public async Task ShipmentService_UpdateShipmentStatus_RecordsHistory()
    {
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var historyRepo = new FakeGenericRepository<ShipmentStatusHistory, int>(_store, _store.ShipmentStatusHistories);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ShipmentService(shipmentRepo, historyRepo, sellerOrderRepo, orderRepo);

        await service.UpdateShipmentStatusAsync(new UpdateShipmentStatusDto
        {
            ShipmentId = 301,
            Status = ShipmentStatus.PickedUp,
            Location = "Cairo",
            Note = "Picked up successfully",
            UpdatedByUserId = _customerId
        });

        var shipment = _store.Shipments.First(s => s.Id == 301);
        Assert.Equal(ShipmentStatus.PickedUp, shipment.Status);
        Assert.NotNull(shipment.ShippedAt);

        var history = _store.ShipmentStatusHistories.Last();
        Assert.Equal(ShipmentStatus.PickedUp, history.Status);
        Assert.Equal("Cairo", history.Location);
        Assert.Equal("Picked up successfully", history.Note);
    }

    [Fact]
    public async Task RefundService_CreateRefund_ExceedsRefundableAmount_Throws()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, new FakePaymentGateway(), orderRepo);

        var dto = new CreateRefundDto
        {
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 200m,
            Reason = "Test",
            RequestedByUserId = _customerId
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateRefundAsync(dto));
    }

    [Fact]
    public async Task RefundService_CreateRefund_Valid_Success()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, new FakePaymentGateway(), orderRepo);

        var dto = new CreateRefundDto
        {
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 50m,
            Reason = "Customer request",
            RequestedByUserId = _customerId
        };

        var result = await service.CreateRefundAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(50m, result.Amount);
        Assert.Equal(RefundStatus.Requested, result.Status);
        Assert.Single(_store.Refunds);
    }

    [Fact]
    public async Task RefundService_ReviewRefund_Approved_Success()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, new FakePaymentGateway(), orderRepo);

        var refund = new Refund
        {
            Id = 401,
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 50m,
            Status = RefundStatus.Requested,
            RequestedByUserId = _customerId,
            CreatedAt = DateTime.UtcNow
        };
        _store.Refunds.Add(refund);

        var result = await service.ReviewRefundAsync(new ReviewRefundDto
        {
            RefundId = 401,
            Status = RefundStatus.Approved,
            ReviewedByUserId = _adminId,
            AdminNote = "Approved"
        });

        Assert.Equal(RefundStatus.Approved, result.Status);
        Assert.Equal(_adminId, result.ReviewedByUserId);
    }

    [Fact]
    public async Task RefundService_ProcessRefund_Completed_UpdatesPayment()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, new FakePaymentGateway(), orderRepo);

        var refund = new Refund
        {
            Id = 402,
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 50m,
            Status = RefundStatus.Approved,
            RequestedByUserId = _customerId,
            CreatedAt = DateTime.UtcNow
        };
        _store.Refunds.Add(refund);

        var result = await service.ProcessRefundAsync(new ProcessRefundDto
        {
            RefundId = 402,
            GatewayRefundId = "gw-refund-1",
            Success = true
        });

        Assert.Equal(RefundStatus.Completed, result.Status);
        var payment = _store.Payments.First(p => p.Id == 201);
        Assert.Equal(50m, payment.RefundedAmount);
    }

    [Fact]
    public async Task ReturnRequestService_CreateReturnRequest_Success()
    {
        var returnRequestRepo = new FakeGenericRepository<ReturnRequest, int>(_store, _store.ReturnRequests);
        var returnPhotoRepo = new FakeGenericRepository<ReturnPhoto, int>(_store, _store.ReturnPhotos);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ReturnRequestService(returnRequestRepo, returnPhotoRepo, sellerOrderRepo, shipmentRepo, refundRepo, paymentRepo, orderRepo);

        var dto = new CreateReturnRequestDto
        {
            SellerOrderId = 101,
            OrderItemId = 1,
            ShipmentId = 301,
            Reason = "Defective product",
            Description = "The item arrived damaged",
            UserId = _customerId
        };

        var result = await service.CreateReturnRequestAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(ReturnRequestStatus.Submitted, result.Status);
        Assert.Equal(_customerId, result.UserId);
        Assert.Single(_store.ReturnRequests);
    }

    [Fact]
    public async Task ReturnRequestService_CreateReturnRequest_WrongShipment_Throws()
    {
        var returnRequestRepo = new FakeGenericRepository<ReturnRequest, int>(_store, _store.ReturnRequests);
        var returnPhotoRepo = new FakeGenericRepository<ReturnPhoto, int>(_store, _store.ReturnPhotos);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ReturnRequestService(returnRequestRepo, returnPhotoRepo, sellerOrderRepo, shipmentRepo, refundRepo, paymentRepo, orderRepo);

        var dto = new CreateReturnRequestDto
        {
            SellerOrderId = 999,
            OrderItemId = 1,
            ShipmentId = 301,
            Reason = "Test",
            UserId = _customerId
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateReturnRequestAsync(dto));
    }

    [Fact]
    public async Task DisputeService_CreateDispute_Success()
    {
        var disputeRepo = new FakeGenericRepository<Dispute, int>(_store, _store.Disputes);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new DisputeService(disputeRepo, sellerOrderRepo, orderRepo);

        var dto = new CreateDisputeDto
        {
            SellerOrderId = 101,
            OrderItemId = 1,
            Reason = "Item not as described",
            Description = "The item does not match the description",
            UserId = _customerId
        };

        var result = await service.CreateDisputeAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(DisputeStatus.Open, result.Status);
        Assert.Equal(_customerId, result.UserId);
        Assert.Single(_store.Disputes);
    }

    [Fact]
    public async Task DisputeService_ResolveDispute_Success()
    {
        var disputeRepo = new FakeGenericRepository<Dispute, int>(_store, _store.Disputes);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new DisputeService(disputeRepo, sellerOrderRepo, orderRepo);

        var dispute = new Dispute
        {
            Id = 501,
            SellerOrderId = 101,
            UserId = _customerId,
            Reason = "Test",
            Status = DisputeStatus.Open,
            CreatedAt = DateTime.UtcNow
        };
        _store.Disputes.Add(dispute);

        var result = await service.ResolveDisputeAsync(new ResolveDisputeDto
        {
            DisputeId = 501,
            Status = DisputeStatus.Resolved,
            Resolution = "Refund issued to customer",
            ResolvedByUserId = _adminId
        });

        Assert.Equal(DisputeStatus.Resolved, result.Status);
        Assert.Equal("Refund issued to customer", result.Resolution);
        Assert.Equal(_adminId, result.ResolvedByUserId);
    }

    [Fact]
    public async Task EarningsService_CreateSellerEarning_Success()
    {
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var adjustmentRepo = new FakeGenericRepository<EarningAdjustment, int>(_store, _store.EarningAdjustments);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new EarningsService(earningRepo, adjustmentRepo, storefrontRepo, sellerOrderRepo, orderRepo);

        var result = await service.CreateSellerEarningAsync(10, 101, 1, 100m, 0.1m, 10m, 90m);

        Assert.NotNull(result);
        Assert.Equal(100m, result.GrossAmount);
        Assert.Equal(10m, result.CommissionAmount);
        Assert.Equal(90m, result.NetAmount);
        Assert.Equal(EarningStatus.Pending, result.Status);
    }

    [Fact]
    public async Task EarningsService_AdjustEarning_UpdatesNetAmount()
    {
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var adjustmentRepo = new FakeGenericRepository<EarningAdjustment, int>(_store, _store.EarningAdjustments);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new EarningsService(earningRepo, adjustmentRepo, storefrontRepo, sellerOrderRepo, orderRepo);

        var earning = new SellerEarning
        {
            Id = 601,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 1,
            GrossAmount = 100m,
            CommissionRate = 0.1m,
            CommissionAmount = 10m,
            NetAmount = 90m,
            Status = EarningStatus.Available,
            CreatedAt = DateTime.UtcNow
        };
        _store.SellerEarnings.Add(earning);

        await service.AdjustEarningAsync(601, -10m, "Refund adjustment", _adminId);

        var updated = _store.SellerEarnings.First(e => e.Id == 601);
        Assert.Equal(80m, updated.NetAmount);
        Assert.Equal(EarningStatus.Adjusted, updated.Status);
        Assert.Single(_store.EarningAdjustments);
    }

    [Fact]
    public async Task EarningsService_GetAvailableBalance_ReturnsCorrect()
    {
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var adjustmentRepo = new FakeGenericRepository<EarningAdjustment, int>(_store, _store.EarningAdjustments);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new EarningsService(earningRepo, adjustmentRepo, storefrontRepo, sellerOrderRepo, orderRepo);

        _store.SellerEarnings.Add(new SellerEarning
        {
            Id = 602,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 1,
            GrossAmount = 100m,
            CommissionRate = 0.1m,
            CommissionAmount = 10m,
            NetAmount = 90m,
            Status = EarningStatus.Available,
            CreatedAt = DateTime.UtcNow,
            PayoutId = null
        });

        _store.SellerEarnings.Add(new SellerEarning
        {
            Id = 603,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 2,
            GrossAmount = 200m,
            CommissionRate = 0.1m,
            CommissionAmount = 20m,
            NetAmount = 180m,
            Status = EarningStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            PayoutId = null
        });

        var balance = await service.GetAvailableBalanceAsync(10);
        Assert.Equal(90m, balance);
    }

    [Fact]
    public async Task PayoutService_CreatePayout_ExceedsBalance_Throws()
    {
        var payoutRepo = new FakeGenericRepository<Payout, int>(_store, _store.Payouts);
        var payoutItemRepo = new FakeGenericRepository<PayoutItem, int>(_store, _store.PayoutItems);
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new PayoutService(payoutRepo, payoutItemRepo, earningRepo, storefrontRepo, orderRepo);

        var dto = new CreatePayoutDto
        {
            StorefrontId = 10,
            Amount = 9999m,
            Method = "Bank"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreatePayoutAsync(dto));
    }

    [Fact]
    public async Task PayoutService_CreatePayout_Valid_Success()
    {
        var payoutRepo = new FakeGenericRepository<Payout, int>(_store, _store.Payouts);
        var payoutItemRepo = new FakeGenericRepository<PayoutItem, int>(_store, _store.PayoutItems);
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new PayoutService(payoutRepo, payoutItemRepo, earningRepo, storefrontRepo, orderRepo);

        _store.SellerEarnings.Add(new SellerEarning
        {
            Id = 604,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 1,
            GrossAmount = 100m,
            CommissionRate = 0.1m,
            CommissionAmount = 10m,
            NetAmount = 90m,
            Status = EarningStatus.Available,
            PayoutId = null,
            CreatedAt = DateTime.UtcNow
        });

        var dto = new CreatePayoutDto
        {
            StorefrontId = 10,
            Amount = 50m,
            Method = "Bank Transfer"
        };

        var result = await service.CreatePayoutAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(50m, result.Amount);
        Assert.Equal(PayoutStatus.Requested, result.Status);
        Assert.Single(_store.Payouts);
    }

    [Fact]
    public async Task PayoutService_ReviewPayout_Approved_Success()
    {
        var payoutRepo = new FakeGenericRepository<Payout, int>(_store, _store.Payouts);
        var payoutItemRepo = new FakeGenericRepository<PayoutItem, int>(_store, _store.PayoutItems);
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new PayoutService(payoutRepo, payoutItemRepo, earningRepo, storefrontRepo, orderRepo);

        var payout = new Payout
        {
            Id = 701,
            StorefrontId = 10,
            Amount = 50m,
            Method = "Bank",
            Status = PayoutStatus.Requested,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _store.Payouts.Add(payout);

        var result = await service.ReviewPayoutAsync(new ReviewPayoutDto
        {
            PayoutId = 701,
            Status = PayoutStatus.Approved,
            ReviewedByUserId = _adminId
        });

        Assert.Equal(PayoutStatus.Approved, result.Status);
    }

    [Fact]
    public async Task PayoutService_ProcessPayout_Completed_MarksEarningsPaid()
    {
        var payoutRepo = new FakeGenericRepository<Payout, int>(_store, _store.Payouts);
        var payoutItemRepo = new FakeGenericRepository<PayoutItem, int>(_store, _store.PayoutItems);
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new PayoutService(payoutRepo, payoutItemRepo, earningRepo, storefrontRepo, orderRepo);

        var payout = new Payout
        {
            Id = 702,
            StorefrontId = 10,
            Amount = 50m,
            Method = "Bank",
            Status = PayoutStatus.Approved,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _store.Payouts.Add(payout);

        _store.PayoutItems.Add(new PayoutItem
        {
            Id = 801,
            PayoutId = 702,
            SellerEarningId = 604,
            Amount = 50m
        });

        var earning = new SellerEarning
        {
            Id = 604,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 1,
            GrossAmount = 100m,
            CommissionRate = 0.1m,
            CommissionAmount = 10m,
            NetAmount = 90m,
            Status = EarningStatus.Available,
            PayoutId = null,
            CreatedAt = DateTime.UtcNow
        };
        _store.SellerEarnings.Add(earning);

        var result = await service.ProcessPayoutAsync(new ProcessPayoutDto
        {
            PayoutId = 702,
            ProcessedByUserId = _adminId,
            Success = true
        });

        Assert.Equal(PayoutStatus.Completed, result.Status);
        var updatedEarning = _store.SellerEarnings.First(e => e.Id == 604);
        Assert.Equal(EarningStatus.Paid, updatedEarning.Status);
        Assert.Equal(702, updatedEarning.PayoutId);
    }

    [Fact]
    public async Task PaymentGateway_CreateCheckoutSession_ReturnsUrl()
    {
        var gateway = new FakePaymentGateway();

        var session = await gateway.CreateCheckoutSessionAsync(new PaymentCheckoutRequestDto
        {
            ParentOrderId = 1,
            Amount = 120m,
            Currency = "EGP",
            CallbackUrl = "https://example.com/callback",
            CancelUrl = "https://example.com/cancel",
            UserId = "user-1"
        });

        Assert.NotNull(session.CheckoutUrl);
        Assert.Contains("paymob.com", session.CheckoutUrl);
        Assert.Equal("pm-1", session.PaymobOrderId);
    }

    [Fact]
    public async Task PaymentGateway_VerifyCallback_InvalidSignature_ReturnsInvalid()
    {
        var gateway = new FakePaymentGateway
        {
            LastCallbackResult = new PaymentCallbackDto { Status = "invalid_signature" }
        };

        var result = await gateway.VerifyCallbackAsync("body", "bad-signature");

        Assert.Equal("invalid_signature", result.Status);
    }

    private sealed class TestHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string? name = null) => new HttpClient();
    }

    [Fact]
    public async Task PaymobGateway_VerifyCallback_ValidHmac_ReturnsParsedCallback()
    {
        // Arrange: realistic nested Paymob callback fixture with all 20 fields.
        var callbackJson = """
            {
              "obj": {
                "amount_cents": 10000,
                "created_at": "2026-12-17T10:00:00Z",
                "currency": "EGP",
                "error_occured": false,
                "has_parent_transaction": false,
                "id": 12345,
                "integration_id": 1234,
                "is_3d_secure": false,
                "is_auth": false,
                "is_capture": true,
                "is_refunded": false,
                "is_standalone_payment": true,
                "is_voided": false,
                "order": { "id": 67890 },
                "owner": "12345",
                "pending": false,
                "source_data": {
                  "pan": "400555****0001",
                  "sub_type": "Visa",
                  "type": "card"
                },
                "success": true
              }
            }
            """;

        var hmacSecret = "test-hmac-secret-key";
        var gateway = new PaymobGateway(
            Options.Create(new PaymobSettings { HmacSecret = hmacSecret }),
            new TestHttpClientFactory());

        // Build HMAC message in exact documented order, no separators.
        // Booleans as lowercase "true"/"false"; null/missing as empty string.
        var hmacMessage = string.Concat(
            "10000", "2026-12-17T10:00:00Z", "EGP",
            "false", "false", "12345", "1234",
            "false", "false", "true", "false", "true", "false",
            "67890", "12345", "false",
            "400555****0001", "Visa", "card",
            "true");

        // Compute expected HMAC independently using .NET's HMACSHA512.
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(hmacSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(hmacMessage));
        var expectedHmac = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();

        // Act
        var result = await gateway.VerifyCallbackAsync(callbackJson, expectedHmac);

        // Assert
        Assert.Equal("paid", result.Status);
        Assert.Equal("12345", result.TransactionId);
        Assert.Equal(100m, result.Amount);
        Assert.Equal("EGP", result.Currency);
        Assert.Equal("67890", result.OrderId);
        Assert.Equal(expectedHmac, result.Signature);
    }

    [Fact]
    public async Task PaymobGateway_VerifyCallback_InvalidHmac_ReturnsInvalidSignature()
    {
        // Arrange
        var callbackJson = """
            {
              "obj": {
                "amount_cents": 10000,
                "created_at": "2026-12-17T10:00:00Z",
                "currency": "EGP",
                "error_occured": false,
                "has_parent_transaction": false,
                "id": 12345,
                "integration_id": 1234,
                "is_3d_secure": false,
                "is_auth": false,
                "is_capture": true,
                "is_refunded": false,
                "is_standalone_payment": true,
                "is_voided": false,
                "order": { "id": 67890 },
                "owner": "12345",
                "pending": false,
                "source_data": {
                  "pan": "400555****0001",
                  "sub_type": "Visa",
                  "type": "card"
                },
                "success": true
              }
            }
            """;

        var gateway = new PaymobGateway(
            Options.Create(new PaymobSettings { HmacSecret = "test-hmac-secret-key" }),
            new TestHttpClientFactory());

        // Act
        var result = await gateway.VerifyCallbackAsync(callbackJson, "tampered-signature");

        // Assert
        Assert.Equal("invalid_signature", result.Status);
    }

    [Fact]
    public async Task PaymobGateway_VerifyCallback_MissingOptionalFields_StillVerifies()
    {
        // Arrange: callback with optional fields missing/null.
        var callbackJson = """
            {
              "obj": {
                "amount_cents": 5000,
                "created_at": "2026-12-17T11:00:00Z",
                "currency": "EGP",
                "id": 99999,
                "integration_id": 1234,
                "is_capture": true,
                "order": { "id": 55555 },
                "success": true
              }
            }
            """;

        var hmacSecret = "test-hmac-secret-key";
        var gateway = new PaymobGateway(
            Options.Create(new PaymobSettings { HmacSecret = hmacSecret }),
            new TestHttpClientFactory());

        // Build HMAC message: missing fields are empty string.
        var hmacMessage = string.Concat(
            "5000", "2026-12-17T11:00:00Z", "EGP",
            "", "", "99999", "1234",
            "", "", "true", "", "", "",
            "55555", "", "",
            "", "", "",
            "true");

        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(hmacSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(hmacMessage));
        var expectedHmac = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();

        // Act
        var result = await gateway.VerifyCallbackAsync(callbackJson, expectedHmac);

        // Assert
        Assert.Equal("paid", result.Status);
        Assert.Equal("99999", result.TransactionId);
        Assert.Equal(50m, result.Amount);
        Assert.Equal("EGP", result.Currency);
        Assert.Equal("55555", result.OrderId);
    }

    [Fact]
    public async Task RefundService_ProcessRefund_GatewayFails_MarksFailed()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var gateway = new FakePaymentGateway { RefundShouldFail = true };
        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, gateway, orderRepo);

        var refund = new Refund
        {
            Id = 403,
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 50m,
            Status = RefundStatus.Approved,
            RequestedByUserId = _customerId,
            CreatedAt = DateTime.UtcNow
        };
        _store.Refunds.Add(refund);

        var result = await service.ProcessRefundAsync(new ProcessRefundDto
        {
            RefundId = 403,
            GatewayRefundId = null,
            Success = true
        });

        Assert.Equal(RefundStatus.Failed, result.Status);
        Assert.Null(result.RefundedAt);
    }

    [Fact]
    public async Task RefundService_CreateRefund_PartialRefund_Success()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, new FakePaymentGateway(), orderRepo);

        var dto = new CreateRefundDto
        {
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 30m,
            Reason = "Partial refund",
            RequestedByUserId = _customerId
        };

        var result = await service.CreateRefundAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(30m, result.Amount);
        Assert.Equal(RefundStatus.Requested, result.Status);
    }

    [Fact]
    public async Task RefundService_ProcessRefund_DuplicateExecution_Throws()
    {
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new RefundService(refundRepo, paymentRepo, sellerOrderRepo, new FakePaymentGateway(), orderRepo);

        var refund = new Refund
        {
            Id = 404,
            PaymentId = 201,
            SellerOrderId = 101,
            Amount = 50m,
            Status = RefundStatus.Completed,
            RequestedByUserId = _customerId,
            RefundedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _store.Refunds.Add(refund);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ProcessRefundAsync(new ProcessRefundDto
            {
                RefundId = 404,
                GatewayRefundId = "gw-1",
                Success = true
            }));
    }

    [Fact]
    public async Task ReturnRequestService_ReviewReturnRequest_Approved_CreatesRefund()
    {
        var returnRequestRepo = new FakeGenericRepository<ReturnRequest, int>(_store, _store.ReturnRequests);
        var returnPhotoRepo = new FakeGenericRepository<ReturnPhoto, int>(_store, _store.ReturnPhotos);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ReturnRequestService(returnRequestRepo, returnPhotoRepo, sellerOrderRepo, shipmentRepo, refundRepo, paymentRepo, orderRepo);

        var rr = new ReturnRequest
        {
            Id = 901,
            SellerOrderId = 101,
            OrderItemId = 1,
            UserId = _customerId,
            ShipmentId = 301,
            Reason = "Test",
            Status = ReturnRequestStatus.Submitted,
            RefundAmount = 50m,
            RequestedAt = DateTime.UtcNow
        };
        _store.ReturnRequests.Add(rr);

        // Set payment to Paid so refund creation can find it
        var payment = _store.Payments.First(p => p.Id == 201);
        payment.Status = PaymentStatus.Paid;

        var result = await service.ReviewReturnRequestAsync(new ReviewReturnRequestDto
        {
            ReturnRequestId = 901,
            Status = ReturnRequestStatus.Approved,
            ReviewedByUserId = _adminId,
            RefundAmount = 50m
        });

        Assert.Equal(ReturnRequestStatus.Approved, result.Status);
        Assert.Single(_store.Refunds);
        var createdRefund = _store.Refunds.First();
        Assert.Equal(50m, createdRefund.Amount);
        Assert.Equal(101, createdRefund.SellerOrderId);
        Assert.Equal(RefundStatus.Requested, createdRefund.Status);
    }

    [Fact]
    public async Task ReturnRequestService_ReviewReturnRequest_Rejected_Success()
    {
        var returnRequestRepo = new FakeGenericRepository<ReturnRequest, int>(_store, _store.ReturnRequests);
        var returnPhotoRepo = new FakeGenericRepository<ReturnPhoto, int>(_store, _store.ReturnPhotos);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var refundRepo = new FakeGenericRepository<Refund, int>(_store, _store.Refunds);
        var paymentRepo = new FakeGenericRepository<Payment, int>(_store, _store.Payments);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ReturnRequestService(returnRequestRepo, returnPhotoRepo, sellerOrderRepo, shipmentRepo, refundRepo, paymentRepo, orderRepo);

        var rr = new ReturnRequest
        {
            Id = 902,
            SellerOrderId = 101,
            OrderItemId = 1,
            UserId = _customerId,
            ShipmentId = 301,
            Reason = "Test",
            Status = ReturnRequestStatus.Submitted,
            RefundAmount = 0m,
            RequestedAt = DateTime.UtcNow
        };
        _store.ReturnRequests.Add(rr);

        var result = await service.ReviewReturnRequestAsync(new ReviewReturnRequestDto
        {
            ReturnRequestId = 902,
            Status = ReturnRequestStatus.Rejected,
            ReviewedByUserId = _adminId,
            RejectionReason = "Ineligible"
        });

        Assert.Equal(ReturnRequestStatus.Rejected, result.Status);
        Assert.Equal("Ineligible", result.RejectionReason);
        Assert.Empty(_store.Refunds);
    }

    [Fact]
    public async Task EarningsService_AdjustEarning_NegativeNetAmount_Throws()
    {
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var adjustmentRepo = new FakeGenericRepository<EarningAdjustment, int>(_store, _store.EarningAdjustments);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new EarningsService(earningRepo, adjustmentRepo, storefrontRepo, sellerOrderRepo, orderRepo);

        var earning = new SellerEarning
        {
            Id = 605,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 1,
            GrossAmount = 10m,
            CommissionRate = 0.1m,
            CommissionAmount = 1m,
            NetAmount = 5m,
            Status = EarningStatus.Available,
            CreatedAt = DateTime.UtcNow
        };
        _store.SellerEarnings.Add(earning);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AdjustEarningAsync(605, -10m, "Over-adjustment", _adminId));
    }

    [Fact]
    public async Task PayoutService_ProcessPayout_CreatesPayoutItems()
    {
        var payoutRepo = new FakeGenericRepository<Payout, int>(_store, _store.Payouts);
        var payoutItemRepo = new FakeGenericRepository<PayoutItem, int>(_store, _store.PayoutItems);
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new PayoutService(payoutRepo, payoutItemRepo, earningRepo, storefrontRepo, orderRepo);

        var payout = new Payout
        {
            Id = 703,
            StorefrontId = 10,
            Amount = 50m,
            Method = "Bank",
            Status = PayoutStatus.Approved,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _store.Payouts.Add(payout);

        _store.SellerEarnings.Add(new SellerEarning
        {
            Id = 606,
            StorefrontId = 10,
            SellerOrderId = 101,
            OrderItemId = 1,
            GrossAmount = 100m,
            CommissionRate = 0.1m,
            CommissionAmount = 10m,
            NetAmount = 50m,
            Status = EarningStatus.Available,
            PayoutId = null,
            CreatedAt = DateTime.UtcNow
        });

        var result = await service.ProcessPayoutAsync(new ProcessPayoutDto
        {
            PayoutId = 703,
            ProcessedByUserId = _adminId,
            Success = true
        });

        Assert.Equal(PayoutStatus.Completed, result.Status);
        Assert.Single(_store.PayoutItems);
        var item = _store.PayoutItems.First();
        Assert.Equal(703, item.PayoutId);
        Assert.Equal(606, item.SellerEarningId);
        Assert.Equal(50m, item.Amount);
    }

    [Fact]
    public async Task PayoutService_ProcessPayout_Failed_MarksPayoutFailed()
    {
        var payoutRepo = new FakeGenericRepository<Payout, int>(_store, _store.Payouts);
        var payoutItemRepo = new FakeGenericRepository<PayoutItem, int>(_store, _store.PayoutItems);
        var earningRepo = new FakeGenericRepository<SellerEarning, int>(_store, _store.SellerEarnings);
        var storefrontRepo = new FakeGenericRepository<Storefront, int>(_store, _store.Storefronts);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new PayoutService(payoutRepo, payoutItemRepo, earningRepo, storefrontRepo, orderRepo);

        var payout = new Payout
        {
            Id = 704,
            StorefrontId = 10,
            Amount = 50m,
            Method = "Bank",
            Status = PayoutStatus.Approved,
            RequestedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _store.Payouts.Add(payout);

        var result = await service.ProcessPayoutAsync(new ProcessPayoutDto
        {
            PayoutId = 704,
            ProcessedByUserId = _adminId,
            Success = false
        });

        Assert.Equal(PayoutStatus.Failed, result.Status);
        Assert.Empty(_store.PayoutItems);
    }

    [Fact]
    public async Task ShipmentService_UpdateShipmentStatus_InvalidTransition_Throws()
    {
        var shipmentRepo = new FakeGenericRepository<Shipment, int>(_store, _store.Shipments);
        var historyRepo = new FakeGenericRepository<ShipmentStatusHistory, int>(_store, _store.ShipmentStatusHistories);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new ShipmentService(shipmentRepo, historyRepo, sellerOrderRepo, orderRepo);

        // Shipment 301 is Pending; cannot go directly to Delivered (must go through PickedUp/InTransit/OutForDelivery)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateShipmentStatusAsync(new UpdateShipmentStatusDto
            {
                ShipmentId = 301,
                Status = ShipmentStatus.Delivered,
                Location = "Cairo",
                Note = "Invalid jump",
                UpdatedByUserId = _customerId
            }));
    }

    [Fact]
    public async Task DisputeService_ResolveDispute_Duplicate_Throws()
    {
        var disputeRepo = new FakeGenericRepository<Dispute, int>(_store, _store.Disputes);
        var sellerOrderRepo = new FakeGenericRepository<SellerOrder, int>(_store, _store.SellerOrders);
        var orderRepo = new FakeOrderRepository(_store);

        var service = new DisputeService(disputeRepo, sellerOrderRepo, orderRepo);

        var dispute = new Dispute
        {
            Id = 502,
            SellerOrderId = 101,
            UserId = _customerId,
            Reason = "Test",
            Status = DisputeStatus.Resolved,
            CreatedAt = DateTime.UtcNow
        };
        _store.Disputes.Add(dispute);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ResolveDisputeAsync(new ResolveDisputeDto
            {
                DisputeId = 502,
                Status = DisputeStatus.Closed,
                Resolution = "Already resolved",
                ResolvedByUserId = _adminId
            }));
    }
}
