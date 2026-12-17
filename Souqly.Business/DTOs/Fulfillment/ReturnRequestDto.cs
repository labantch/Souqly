using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Fulfillment;

public class ReturnRequestDto
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int OrderItemId { get; set; }
    public Guid UserId { get; set; }
    public int ShipmentId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public string? ImagesJson { get; set; }
    public ReturnRequestStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? RejectionReason { get; set; }
    public int? ReturnShipmentId { get; set; }
    public decimal RefundAmount { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class CreateReturnRequestDto
{
    public int SellerOrderId { get; set; }
    public int OrderItemId { get; set; }
    public int ShipmentId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public Guid UserId { get; set; }
}

public class ReviewReturnRequestDto
{
    public int ReturnRequestId { get; set; }
    public ReturnRequestStatus Status { get; set; }
    public Guid ReviewedByUserId { get; set; }
    public string? RejectionReason { get; set; }
    public int? ReturnShipmentId { get; set; }
    public decimal RefundAmount { get; set; }
}
