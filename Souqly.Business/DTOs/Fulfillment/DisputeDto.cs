using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Fulfillment;

public class DisputeDto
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
}

public class CreateDisputeDto
{
    public int SellerOrderId { get; set; }
    public int? OrderItemId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public string? EvidenceJson { get; set; }
    public Guid UserId { get; set; }
}

public class ResolveDisputeDto
{
    public int DisputeId { get; set; }
    public DisputeStatus Status { get; set; }
    public string? Resolution { get; set; }
    public Guid ResolvedByUserId { get; set; }
}
