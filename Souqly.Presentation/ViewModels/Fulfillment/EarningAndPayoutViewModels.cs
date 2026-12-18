using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Fulfillment;

public class SellerEarningViewModel
{
    public int Id { get; set; }
    public int StorefrontId { get; set; }
    public int SellerOrderId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetAmount { get; set; }
    public EarningStatus Status { get; set; }
    public DateTime? AvailableAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EarningsDashboardViewModel
{
    public int StorefrontId { get; set; }
    public string StorefrontName { get; set; } = null!;
    public decimal AvailableBalance { get; set; }
    public decimal PendingBalance { get; set; }
    public decimal PaidBalance { get; set; }
    public List<SellerEarningViewModel> Earnings { get; set; } = new();
}

public class CreatePayoutViewModel
{
    [Range(1, int.MaxValue)]
    public int StorefrontId { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [StringLength(50)]
    public string? Method { get; set; }
}

public class PayoutViewModel
{
    public int Id { get; set; }
    public int StorefrontId { get; set; }
    public decimal Amount { get; set; }
    public string? Method { get; set; }
    public PayoutStatus Status { get; set; }
    public string? Reference { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ReviewPayoutViewModel
{
    [Range(1, int.MaxValue)]
    public int PayoutId { get; set; }

    [Required]
    public PayoutStatus Status { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}
