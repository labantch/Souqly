using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Domain.Entities.Fulfillment;

public class SellerEarning
{
    public int Id { get; set; }
    public int StorefrontId { get; set; }
    public int SellerOrderId { get; set; }
    public int OrderItemId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetAmount { get; set; }
    public EarningStatus Status { get; set; }
    public DateTime? AvailableAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public int? PayoutId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Storefront Storefront { get; set; } = null!;
    public SellerOrder SellerOrder { get; set; } = null!;
    public OrderItem OrderItem { get; set; } = null!;
    public Payout? Payout { get; set; }
    public ICollection<PayoutItem> PayoutItems { get; set; } = new List<PayoutItem>();
}