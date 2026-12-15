namespace Souqly.Domain.Entities.Platform;

// Durable integration hand-off. The Payments module calculates the refundable amount
// from the payment method and performs/records the actual gateway refund.
public class HubExceptionRefundRequest
{
    public long Id { get; set; }
    public int SellerOrderId { get; set; }
    public int? HubReceiptId { get; set; }
    public Guid? RequestedByAdminId { get; set; }
    public string RefundPolicy { get; set; } = "Full";
    public string Reason { get; set; } = null!;
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
