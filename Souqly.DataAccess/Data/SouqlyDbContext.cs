
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Hubs;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Identity;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Entities.Platform;

namespace Souqly.DataAccess.Data;

public class SouqlyDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    private readonly HubScope _hubScope;

    public SouqlyDbContext(
        DbContextOptions<SouqlyDbContext> options,
        HubScope hubScope) : base(options)
    {
        _hubScope = hubScope;
    }

    // Orders
    public DbSet<ParentOrder> ParentOrders => Set<ParentOrder>();
    public DbSet<SellerOrder> SellerOrders => Set<SellerOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<CancellationRequest> CancellationRequests => Set<CancellationRequest>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

    // Custom Requests
    public DbSet<CustomRequest> CustomRequests => Set<CustomRequest>();
    public DbSet<CustomRequestImage> CustomRequestImages => Set<CustomRequestImage>();

    // Catalog
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewImage> ReviewImages => Set<ReviewImage>();

    // Platform
    public DbSet<Storefront> Storefronts => Set<Storefront>();
    public DbSet<Governorate> Governorates => Set<Governorate>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<SellerApplication> SellerApplications => Set<SellerApplication>();
    public DbSet<SellerGovernorate> SellerGovernorates => Set<SellerGovernorate>();
    public DbSet<DeliveryProvider> DeliveryProviders => Set<DeliveryProvider>();

    // Hubs
    public DbSet<Hub> Hubs => Set<Hub>();
    public DbSet<HubStaff> HubStaff => Set<HubStaff>();
    public DbSet<HubTransit> HubTransits => Set<HubTransit>();
    public DbSet<HubReceipt> HubReceipts => Set<HubReceipt>();
    public DbSet<HubReceiptPhoto> HubReceiptPhotos => Set<HubReceiptPhoto>();
    public DbSet<HubReceiptStatusHistory> HubReceiptStatusHistories => Set<HubReceiptStatusHistory>();
    public DbSet<HubHoliday> HubHolidays => Set<HubHoliday>();
    public DbSet<HubGovernorateAssignment> HubGovernorateAssignments => Set<HubGovernorateAssignment>();
    public DbSet<HubExceptionRefundRequest> HubExceptionRefundRequests => Set<HubExceptionRefundRequest>();

    // Platform Services
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<AIUsage> AIUsages => Set<AIUsage>();

    // Fulfillment
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentStatusHistory> ShipmentStatusHistories => Set<ShipmentStatusHistory>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<ReturnPhoto> ReturnPhotos => Set<ReturnPhoto>();
    public DbSet<SellerEarning> SellerEarnings => Set<SellerEarning>();
    public DbSet<Payout> Payouts => Set<Payout>();
    public DbSet<PayoutItem> PayoutItems => Set<PayoutItem>();
    public DbSet<EarningAdjustment> EarningAdjustments => Set<EarningAdjustment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(
            typeof(SouqlyDbContext).Assembly);

        // Row-level isolation for Hub Staff.
        // Hub services also project to DTOs that contain no financial fields.

        builder.Entity<SellerOrder>().HasQueryFilter(order =>
            !_hubScope.IsHubStaff ||
            _hubScope.BypassHubFilter ||
            (_hubScope.HubId != null &&
             order.HubId == _hubScope.HubId));

        builder.Entity<HubReceipt>().HasQueryFilter(receipt =>
            !_hubScope.IsHubStaff ||
            _hubScope.BypassHubFilter ||
            (_hubScope.HubId != null &&
             receipt.HubId == _hubScope.HubId));
    }
}
