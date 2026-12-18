using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Fulfillment;

public class SellerEarningDto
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
}

public class PayoutDto
{
    public int Id { get; set; }
    public int StorefrontId { get; set; }
    public decimal Amount { get; set; }
    public string? Method { get; set; }
    public PayoutStatus Status { get; set; }
    public string? Reference { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public Guid? ProcessedByUserId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreatePayoutDto
{
    public int StorefrontId { get; set; }
    public decimal Amount { get; set; }
    public string? Method { get; set; }
}

public class ReviewPayoutDto
{
    public int PayoutId { get; set; }
    public PayoutStatus Status { get; set; }
    public Guid ReviewedByUserId { get; set; }
    public string? Notes { get; set; }
}

public class ProcessPayoutDto
{
    public int PayoutId { get; set; }
    public Guid ProcessedByUserId { get; set; }
    public bool Success { get; set; }
}

public class PayoutItemDto
{
    public int Id { get; set; }
    public int PayoutId { get; set; }
    public int SellerEarningId { get; set; }
    public decimal Amount { get; set; }
}
