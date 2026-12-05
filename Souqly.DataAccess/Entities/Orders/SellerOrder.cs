using Souqly.DataAccess.Entities.Catalog;
using Souqly.DataAccess.Entities.Hubs;
using Souqly.DataAccess.Entities.CustomRequests;
using Souqly.DataAccess.Enums;

namespace Souqly.DataAccess.Entities.Orders;

public class SellerOrder
{
    public int Id { get; set; }
    public int ParentOrderId { get; set; }
    public int StorefrontId { get; set; }
    public int HubId { get; set; }
    public int? CustomRequestId { get; set; }
    public string Reference { get; set; } = null!;
    public SellerOrderStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal CodBalance { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionBasis { get; set; }
    public decimal CommissionAmount { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public int PrepDays { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime? HandInDate { get; set; }
    public DateTime? LateFlaggedAt { get; set; }
    public string? SellerCourierName { get; set; }
    public string? SellerTrackingRef { get; set; }
    public DateTime? PaymentExpiresAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ParentOrder ParentOrder { get; set; } = null!;
    public Storefront Storefront { get; set; } = null!;
    public Hub Hub { get; set; } = null!;
    public CustomRequest? CustomRequest { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();



}
