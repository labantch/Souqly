using Souqly.DataAccess.Enums;

namespace Souqly.DataAccess.Entities.Orders;

public class CancellationRequest
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string? Reason { get; set; }
    public CancellationStatus Status { get; set; }
    public Guid? DecidedByUserId { get; set; }
    public string? DecisionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? RestockOutcome { get; set; }

    public SellerOrder SellerOrder { get; set; } = null!;
}
