using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Domain.Entities.Fulfillment;

public class Refund
{
    public int Id { get; set; }
    public int PaymentId { get; set; }
    public int SellerOrderId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public RefundStatus Status { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? AdminNote { get; set; }
    public DateTime? RefundedAt { get; set; }
    public string? GatewayRefundId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Payment Payment { get; set; } = null!;
    public SellerOrder SellerOrder { get; set; } = null!;
}