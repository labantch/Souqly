using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Fulfillment;

public class RefundDto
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
}

public class CreateRefundDto
{
    public int PaymentId { get; set; }
    public int SellerOrderId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public Guid RequestedByUserId { get; set; }
}

public class ReviewRefundDto
{
    public int RefundId { get; set; }
    public RefundStatus Status { get; set; }
    public Guid ReviewedByUserId { get; set; }
    public string? AdminNote { get; set; }
}

public class ProcessRefundDto
{
    public int RefundId { get; set; }
    public string? GatewayRefundId { get; set; }
    public bool Success { get; set; }
}
