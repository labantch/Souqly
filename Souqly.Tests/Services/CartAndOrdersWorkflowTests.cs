using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.DTOs.Platform;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services.Cart___Orders;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;
using Souqly.Tests.Fakes;
using Xunit;

namespace Souqly.Tests.Services;

public class CartAndOrdersTestHarness
{
    public InMemoryOrderTestStore Store { get; } = new();
    public Guid CustomerId { get; } = Guid.NewGuid();
    public Guid OtherCustomerId { get; } = Guid.NewGuid();
    public Guid Seller1Id { get; } = Guid.NewGuid();
    public Guid Seller2Id { get; } = Guid.NewGuid();
    public Guid AdminId { get; } = Guid.NewGuid();

    public CartService CartService { get; }
    public OrderService OrderService { get; }
    public SellerOrderService SellerOrderService { get; }
    public CancellationService CancellationService { get; }
    public CustomRequestService CustomRequestService { get; }

    public CartAndOrdersTestHarness()
    {
        Store.AdminUserIds.Add(AdminId);

        Store.Hubs.Add(new Hub
        {
            Id = 1,
            Code = "CAI",
            Name = "Greater Cairo Hub",
            GovernorateId = 1,
            HandlingDays = 1,
            WorkingDays = "Saturday,Sunday,Monday,Tuesday,Wednesday,Thursday",
            ClosedDays = "Friday",
            IsActive = true
        });

        Store.Storefronts.AddRange(
        [
            new Storefront
            {
                Id = 10,
                SellerUserId = Seller1Id,
                NameEn = "Pottery Studio",
                NameAr = "استوديو الفخار",
                Status = "Approved",
                AcceptsCustomRequests = true
            },
            new Storefront
            {
                Id = 20,
                SellerUserId = Seller2Id,
                NameEn = "Brass Workshop",
                NameAr = "ورشة النحاس",
                Status = "Approved",
                AcceptsCustomRequests = false
            }
        ]);

        Store.Products.AddRange(
        [
            new Product
            {
                Id = 101,
                StorefrontId = 10,
                CategoryId = 1,
                NameEn = "Clay Vase",
                Price = 200m,
                Stock = 5,
                Status = ProductStatus.Approved,
                FulfillmentType = FulfillmentType.ReadyMade,
                PrepDays = 2,
                AcceptsCustomRequests = true,
                Storefront = Store.Storefronts[0]
            },
            new Product
            {
                Id = 102,
                StorefrontId = 20,
                CategoryId = 1,
                NameEn = "Hammered Tray",
                Price = 300m,
                Stock = 4,
                Status = ProductStatus.Approved,
                FulfillmentType = FulfillmentType.MadeToOrder,
                PrepDays = 5,
                AcceptsCustomRequests = false,
                Storefront = Store.Storefronts[1]
            },
            new Product
            {
                Id = 103,
                StorefrontId = 10,
                CategoryId = 1,
                NameEn = "Draft Bowl",
                Price = 150m,
                Stock = 3,
                Status = ProductStatus.Draft,
                FulfillmentType = FulfillmentType.ReadyMade,
                PrepDays = 1,
                Storefront = Store.Storefronts[0]
            }
        ]);

        var cartRepo = new InMemoryCartRepository(Store);
        var orderRepo = new InMemoryOrderRepository(Store);
        var cancelRepo = new InMemoryCancellationRepository(Store);
        var customRepo = new InMemoryCustomRequestRepository(Store);

        var parentOrderRepo = new InMemoryGenericRepository<ParentOrder, int>(Store, Store.ParentOrders, p => p.Id, p => { if (p.Id == 0) p.Id = Store.NextId++; });
        var sellerOrderRepo = new InMemoryGenericRepository<SellerOrder, int>(Store, Store.SellerOrders, s => s.Id, s => { if (s.Id == 0) s.Id = Store.NextId++; });
        var idempotencyRepo = new InMemoryGenericRepository<IdempotencyKey, Guid>(Store, Store.IdempotencyKeys, k => k.Key);
        var historyRepo = new InMemoryGenericRepository<OrderStatusHistory, int>(Store, Store.OrderStatusHistories, h => h.Id, h => { if (h.Id == 0) h.Id = Store.NextId++; });
        var customGenericRepo = new InMemoryGenericRepository<CustomRequest, int>(Store, Store.CustomRequests, c => c.Id, c => { if (c.Id == 0) c.Id = Store.NextId++; });
        var customImgRepo = new InMemoryGenericRepository<CustomRequestImage, int>(Store, Store.CustomRequestImages, i => i.Id, i => { if (i.Id == 0) i.Id = Store.NextId++; });

        CartService = new CartService(cartRepo);
        OrderService = new OrderService(cartRepo, orderRepo, parentOrderRepo, sellerOrderRepo, idempotencyRepo, historyRepo, new NoopNotificationService());
        SellerOrderService = new SellerOrderService(orderRepo, historyRepo, new NoopEarningsService());
        CancellationService = new CancellationService(cancelRepo);
        CustomRequestService = new CustomRequestService(customRepo, customGenericRepo, customImgRepo, parentOrderRepo, sellerOrderRepo, idempotencyRepo, historyRepo);
    }
}

public class CartServiceTests
{
    [Fact]
    public async Task Add_Update_Remove_And_Clear_Cart_Work_With_Stock_Validation()
    {
        var h = new CartAndOrdersTestHarness();

        await h.CartService.AddToCartAsync(h.CustomerId, 101, 2);
        var cart = await h.CartService.GetCartAsync(h.CustomerId);
        Assert.Single(cart.Items);
        Assert.Equal(400m, cart.TotalPrice);

        await h.CartService.UpdateQuantityAsync(h.CustomerId, 101, 3);
        cart = await h.CartService.GetCartAsync(h.CustomerId);
        Assert.Equal(3, cart.Items[0].Quantity);
        Assert.Equal(600m, cart.TotalPrice);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CartService.UpdateQuantityAsync(h.CustomerId, 101, 10));

        await h.CartService.RemoveFromCartAsync(h.CustomerId, 101);
        cart = await h.CartService.GetCartAsync(h.CustomerId);
        Assert.Empty(cart.Items);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CartService.AddToCartAsync(h.CustomerId, 103, 1));
    }
}

public class OrderAndCheckoutTests
{
    [Fact]
    public async Task MultiSeller_Online_Checkout_Preserves_Cart_Until_Confirmed_And_Handles_Idempotency()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 2); // 400 EGP, Store 10
        await h.CartService.AddToCartAsync(h.CustomerId, 102, 1); // 300 EGP, Store 20

        var key = Guid.NewGuid();
        var parentId = await h.OrderService.CreateOrderAsync(h.CustomerId, key, PaymentMethod.Online, 1, 50m, 0.10m, 0m);
        var retryParentId = await h.OrderService.CreateOrderAsync(h.CustomerId, key, PaymentMethod.Online, 1, 50m, 0.10m, 0m);

        Assert.Equal(parentId, retryParentId);
        Assert.Single(h.Store.ParentOrders);
        Assert.Equal(2, h.Store.SellerOrders.Count);

        var parent = h.Store.ParentOrders[0];
        Assert.Equal(800m, parent.GrandTotal); // (400+50) + (300+50)
        Assert.All(parent.SellerOrders, so =>
        {
            Assert.Equal(SellerOrderStatus.AwaitingPayment, so.Status);
            Assert.NotNull(so.PaymentExpiresAt);
        });

        // Cart is NOT cleared before payment confirmation
        var cartBeforeConfirm = await h.CartService.GetCartAsync(h.CustomerId);
        Assert.Equal(2, cartBeforeConfirm.Items.Count);

        // Seller cannot accept while AwaitingPayment
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.SellerOrderService.AcceptOrderAsync(parent.SellerOrders.First().Id, h.Seller1Id));

        // Confirm online payment -> transitions to Pending and clears cart
        await h.OrderService.ConfirmOnlinePaymentAsync(parentId, h.CustomerId);
        Assert.All(parent.SellerOrders, so => Assert.Equal(SellerOrderStatus.Pending, so.Status));
        Assert.Empty((await h.CartService.GetCartAsync(h.CustomerId)).Items);
    }

    [Fact]
    public async Task Cod_Checkout_Splits_Deposit_Across_SellerOrders_And_Clears_Cart()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 2); // 400 + 50 = 450
        await h.CartService.AddToCartAsync(h.CustomerId, 102, 1); // 300 + 50 = 350

        // Total = 800, 20% deposit = 160 total (NOT 160 per seller)
        var parentId = await h.OrderService.CreateOrderAsync(h.CustomerId, Guid.NewGuid(), PaymentMethod.COD, 1, 50m, 0.10m, 160m);
        var order = await h.OrderService.GetOrderByIdAsync(parentId, h.CustomerId);

        Assert.NotNull(order);
        Assert.Equal(800m, order!.GrandTotal);
        Assert.Equal(160m, order.SellerOrders.Sum(so => so.DepositAmount));
        Assert.Equal(640m, order.SellerOrders.Sum(so => so.CodBalance));
        Assert.All(order.SellerOrders, so => Assert.Equal(SellerOrderStatus.Pending, so.Status));
        Assert.Empty((await h.CartService.GetCartAsync(h.CustomerId)).Items);
    }

    [Fact]
    public async Task Expired_Online_Order_Cancels_And_Restores_Stock()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 2); // Stock 5 -> 3

        var parentId = await h.OrderService.CreateOrderAsync(h.CustomerId, Guid.NewGuid(), PaymentMethod.Online, 1, 50m, 0.10m, 0m);
        Assert.Equal(3, h.Store.Products.First(p => p.Id == 101).Stock);

        h.Store.SellerOrders[0].PaymentExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        var expiredCount = await h.OrderService.ExpireAwaitingPaymentOrdersAsync();

        Assert.Equal(1, expiredCount);
        Assert.Equal(5, h.Store.Products.First(p => p.Id == 101).Stock);
        Assert.Equal(SellerOrderStatus.Cancelled, h.Store.SellerOrders[0].Status);
        Assert.Equal(ParentOrderStatus.Cancelled, h.Store.ParentOrders[0].Status);
    }
}

public class SellerOrderAndCancellationTests
{
    [Fact]
    public async Task Seller_Lifecycle_Enforces_Ownership_Transitions_And_Cancellation_Block()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 1);
        var parentId = await h.OrderService.CreateOrderAsync(h.CustomerId, Guid.NewGuid(), PaymentMethod.COD, 1, 50m, 0.10m, 50m);
        var soId = h.Store.SellerOrders[0].Id;

        // Wrong seller blocked
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.SellerOrderService.AcceptOrderAsync(soId, h.Seller2Id));

        await h.SellerOrderService.AcceptOrderAsync(soId, h.Seller1Id);
        Assert.Equal(SellerOrderStatus.Accepted, h.Store.SellerOrders[0].Status);

        // Invalid jump blocked (Accepted -> InboundToHub)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.SellerOrderService.UpdateStatusAsync(soId, h.Seller1Id, SellerOrderStatus.InboundToHub));

        await h.SellerOrderService.UpdateStatusAsync(soId, h.Seller1Id, SellerOrderStatus.Processing);
        await h.SellerOrderService.UpdateFulfillmentInfoAsync(soId, h.Seller1Id, "Bosta", "TRK-999");

        // Seller cannot set AtHub/Shipped/Completed
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.SellerOrderService.UpdateStatusAsync(soId, h.Seller1Id, SellerOrderStatus.AtHub));

        // Customer requests cancellation -> blocks Sent to Hub while Pending
        await h.CancellationService.RequestCancellationAsync(soId, h.CustomerId, "Need different color");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CancellationService.RequestCancellationAsync(soId, h.CustomerId, "Duplicate request"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.SellerOrderService.UpdateStatusAsync(soId, h.Seller1Id, SellerOrderStatus.InboundToHub));

        var cancelId = h.Store.CancellationRequests[0].Id;

        // Reject requires reason
        await Assert.ThrowsAsync<ArgumentException>(() =>
            h.CancellationService.RejectCancellationAsync(cancelId, h.Seller1Id, ""));

        await h.CancellationService.RejectCancellationAsync(cancelId, h.Seller1Id, "Already glazed");
        Assert.Equal(SellerOrderStatus.Processing, h.Store.SellerOrders[0].Status);

        // Customer escalates to admin and admin approves -> restores stock and cancels order
        await h.CancellationService.EscalateCancellationAsync(cancelId, h.CustomerId);
        await h.CancellationService.ApproveCancellationAsync(cancelId, h.AdminId, "Approved exception", "Restocked");

        Assert.Equal(SellerOrderStatus.Cancelled, h.Store.SellerOrders[0].Status);
        Assert.Equal(ParentOrderStatus.Cancelled, h.Store.ParentOrders[0].Status);
        Assert.Equal(5, h.Store.Products.First(p => p.Id == 101).Stock);
    }

    [Fact]
    public async Task Customer_OneClick_Cancel_Works_Only_When_Pending()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 2);
        var parentId = await h.OrderService.CreateOrderAsync(h.CustomerId, Guid.NewGuid(), PaymentMethod.COD, 1, 50m, 0.10m, 90m);
        var soId = h.Store.SellerOrders[0].Id;

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.OrderService.CustomerCancelPendingSellerOrderAsync(soId, h.OtherCustomerId));

        await h.OrderService.CustomerCancelPendingSellerOrderAsync(soId, h.CustomerId, "Changed my mind");
        Assert.Equal(SellerOrderStatus.Cancelled, h.Store.SellerOrders[0].Status);
        Assert.Equal(5, h.Store.Products.First(p => p.Id == 101).Stock);
    }

    [Fact]
    public async Task Customer_Can_Withdraw_Pending_Cancellation_And_TimedOut_Requests_Escalate()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 1);
        await h.OrderService.CreateOrderAsync(h.CustomerId, Guid.NewGuid(), PaymentMethod.COD, 1, 50m, 0.10m, 50m);
        var soId = h.Store.SellerOrders[0].Id;

        await h.SellerOrderService.AcceptOrderAsync(soId, h.Seller1Id);
        await h.CancellationService.RequestCancellationAsync(soId, h.CustomerId, "Need to change item");
        var cancelId = h.Store.CancellationRequests[0].Id;

        await h.CancellationService.WithdrawCancellationAsync(cancelId, h.CustomerId);
        Assert.Equal(CancellationStatus.Withdrawn, h.Store.CancellationRequests[0].Status);

        // New request can now be submitted and times out after 48h -> Escalated
        await h.CancellationService.RequestCancellationAsync(soId, h.CustomerId, "Second request");
        var secondCancel = h.Store.CancellationRequests[1];
        secondCancel.CreatedAt = DateTime.UtcNow.AddHours(-49);

        var escalatedCount = await h.CancellationService.EscalateTimedOutRequestsAsync(48);
        Assert.Equal(1, escalatedCount);
        Assert.Equal(CancellationStatus.Escalated, secondCancel.Status);
    }

    [Fact]
    public async Task Seller_Reject_Order_Cancels_And_Restores_Stock()
    {
        var h = new CartAndOrdersTestHarness();
        await h.CartService.AddToCartAsync(h.CustomerId, 101, 2);
        await h.OrderService.CreateOrderAsync(h.CustomerId, Guid.NewGuid(), PaymentMethod.COD, 1, 50m, 0.10m, 90m);
        var soId = h.Store.SellerOrders[0].Id;

        await h.SellerOrderService.RejectOrderAsync(soId, h.Seller1Id, "Out of glaze material");
        Assert.Equal(SellerOrderStatus.Cancelled, h.Store.SellerOrders[0].Status);
        Assert.Equal(ParentOrderStatus.Cancelled, h.Store.ParentOrders[0].Status);
        Assert.Equal(5, h.Store.Products.First(p => p.Id == 101).Stock);
    }
}

public class CustomRequestServiceTests
{
    [Fact]
    public async Task CustomRequest_Enforces_ImageLimit_Quote_Lifecycle_And_OrderConversion()
    {
        var h = new CartAndOrdersTestHarness();

        // Max 3 images enforced
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CustomRequestService.SubmitRequestAsync(
                h.CustomerId, 10, 101, "Custom blue glaze", 1, null,
                new[] { "/a.jpg", "/b.jpg", "/c.jpg", "/d.jpg" }));

        // Storefront with custom requests disabled is rejected
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CustomRequestService.SubmitRequestAsync(
                h.CustomerId, 20, null, "Custom tray", 1, null, Array.Empty<string>()));

        var reqId = await h.CustomRequestService.SubmitRequestAsync(
            h.CustomerId, 10, 101, "Custom turquoise glaze", 2, DateTime.UtcNow.AddDays(10),
            new[] { "/img1.jpg", "/img2.png" });

        // Ownership checks
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.CustomRequestService.SendQuoteAsync(reqId, h.Seller2Id, 500m, 4));

        await h.CustomRequestService.SendQuoteAsync(reqId, h.Seller1Id, 600m, 4);
        Assert.Equal(CustomRequestStatus.Quoted, h.Store.CustomRequests[0].Status);

        // Accepting quote moves to Accepted (NOT ConvertedToOrder yet)
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.CustomRequestService.AcceptQuoteAsync(reqId, h.OtherCustomerId));

        await h.CustomRequestService.AcceptQuoteAsync(reqId, h.CustomerId);
        Assert.Equal(CustomRequestStatus.Accepted, h.Store.CustomRequests[0].Status);

        // Convert to order -> full online, SellerOrder starts in Accepted, status becomes ConvertedToOrder
        var key = Guid.NewGuid();
        var parentOrderId = await h.CustomRequestService.ConvertToOrderAsync(reqId, h.CustomerId, key, 1, 50m, 0.10m);
        var retryOrderId = await h.CustomRequestService.ConvertToOrderAsync(reqId, h.CustomerId, key, 1, 50m, 0.10m);

        Assert.Equal(parentOrderId, retryOrderId);
        Assert.Equal(CustomRequestStatus.ConvertedToOrder, h.Store.CustomRequests[0].Status);
        var sellerOrder = h.Store.SellerOrders.Single(s => s.CustomRequestId == reqId);
        Assert.Equal(SellerOrderStatus.Accepted, sellerOrder.Status);
        Assert.Equal(PaymentMethod.Online, sellerOrder.PaymentMethod);
        Assert.Equal(600m, sellerOrder.Subtotal);
        Assert.Equal(650m, h.Store.ParentOrders.Single(p => p.Id == parentOrderId).GrandTotal);
    }

    [Fact]
    public async Task Expired_Quote_And_Rejected_Quote_Cannot_Be_Converted()
    {
        var h = new CartAndOrdersTestHarness();
        var req1 = await h.CustomRequestService.SubmitRequestAsync(h.CustomerId, 10, null, "Custom piece 1", 1, null, Array.Empty<string>());
        await h.CustomRequestService.SendQuoteAsync(req1, h.Seller1Id, 400m, 3);
        h.Store.CustomRequests.First(c => c.Id == req1).QuoteValidUntil = DateTime.UtcNow.AddHours(-1);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CustomRequestService.AcceptQuoteAsync(req1, h.CustomerId));
        Assert.Equal(CustomRequestStatus.Expired, h.Store.CustomRequests.First(c => c.Id == req1).Status);

        var req2 = await h.CustomRequestService.SubmitRequestAsync(h.CustomerId, 10, null, "Custom piece 2", 1, null, Array.Empty<string>());
        await h.CustomRequestService.SendQuoteAsync(req2, h.Seller1Id, 400m, 3);
        await h.CustomRequestService.RejectQuoteAsync(req2, h.CustomerId);
        Assert.Equal(CustomRequestStatus.Withdrawn, h.Store.CustomRequests.First(c => c.Id == req2).Status);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            h.CustomRequestService.ConvertToOrderAsync(req2, h.CustomerId, Guid.NewGuid(), 1, 50m, 0.10m));
    }

    [Fact]
    public async Task Seller_Can_Decline_CustomRequest_And_Unanswered_Request_Expires()
    {
        var h = new CartAndOrdersTestHarness();
        var req1 = await h.CustomRequestService.SubmitRequestAsync(h.CustomerId, 10, null, "Custom mug", 1, null, Array.Empty<string>());
        await h.CustomRequestService.DeclineRequestAsync(req1, h.Seller1Id, "Kiln full this month");

        var declined = h.Store.CustomRequests.First(c => c.Id == req1);
        Assert.Equal(CustomRequestStatus.Declined, declined.Status);
        Assert.Equal("Kiln full this month", declined.DeclineReason);

        var req2 = await h.CustomRequestService.SubmitRequestAsync(h.CustomerId, 10, null, "Custom bowl", 1, null, Array.Empty<string>());
        h.Store.CustomRequests.First(c => c.Id == req2).ResponseDueAt = DateTime.UtcNow.AddMinutes(-5);

        var expired = await h.CustomRequestService.ExpireOverdueRequestsAsync();
        Assert.Equal(1, expired);
        Assert.Equal(CustomRequestStatus.Expired, h.Store.CustomRequests.First(c => c.Id == req2).Status);
    }
}

internal sealed class NoopNotificationService : INotificationService
{
    public Task<IReadOnlyList<NotificationDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NotificationDto>>(Array.Empty<NotificationDto>());

    public Task MarkAsReadAsync(Guid userId, long notificationId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task CreateAsync(Guid userId, string title, string message, string typeKey = "Info", string? actionUrl = null, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}

internal sealed class NoopEarningsService : IEarningsService
{
    public Task<SellerEarningDto> CreateSellerEarningAsync(int storefrontId, int sellerOrderId, int orderItemId,
        decimal grossAmount, decimal commissionRate, decimal commissionAmount, decimal netAmount) =>
        Task.FromResult(new SellerEarningDto
        {
            StorefrontId = storefrontId,
            SellerOrderId = sellerOrderId,
            GrossAmount = grossAmount,
            CommissionRate = commissionRate,
            CommissionAmount = commissionAmount,
            NetAmount = netAmount
        });

    public Task<IReadOnlyList<SellerEarningDto>> GetSellerEarningsByStorefrontAsync(int storefrontId) =>
        Task.FromResult<IReadOnlyList<SellerEarningDto>>(Array.Empty<SellerEarningDto>());

    public Task<IReadOnlyList<SellerEarningDto>> GetAvailableEarningsByStorefrontAsync(int storefrontId) =>
        Task.FromResult<IReadOnlyList<SellerEarningDto>>(Array.Empty<SellerEarningDto>());

    public Task<IReadOnlyList<SellerEarningDto>> GetPendingEarningsByStorefrontAsync(int storefrontId) =>
        Task.FromResult<IReadOnlyList<SellerEarningDto>>(Array.Empty<SellerEarningDto>());

    public Task<IReadOnlyList<SellerEarningDto>> GetAllSellerEarningsAsync() =>
        Task.FromResult<IReadOnlyList<SellerEarningDto>>(Array.Empty<SellerEarningDto>());

    public Task AdjustEarningAsync(int sellerEarningId, decimal amount, string? reason, Guid? adminUserId) => Task.CompletedTask;

    public Task<decimal> GetAvailableBalanceAsync(int storefrontId) => Task.FromResult(0m);
}
