using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Domain.Entities.Fulfillment;

public class Payment
{
    public int Id { get; set; }
    public int ParentOrderId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? TransactionId { get; set; }
    public string? GatewayResponse { get; set; }
    public DateTime? PaidAt { get; set; }
    public decimal RefundedAmount { get; set; }
    public DateTime? RefundedAt { get; set; }
    public string? RefundReason { get; set; }
    public string? Gateway { get; set; }
    public string? PaymobOrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ParentOrder ParentOrder { get; set; } = null!;
    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}