using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Domain.Entities.Fulfillment;

public class Dispute
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public Guid UserId { get; set; }
    public int? OrderItemId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public string? EvidenceJson { get; set; }
    public DisputeStatus Status { get; set; }
    public string? Resolution { get; set; }
    public Guid? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public SellerOrder SellerOrder { get; set; } = null!;
    public OrderItem? OrderItem { get; set; }
}