using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Orders;

public class CancellationRequestDto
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
    public int ParentOrderId { get; set; }
    public string? SellerOrderReference { get; set; }
    public SellerOrderStatus? SellerOrderStatus { get; set; }
}
