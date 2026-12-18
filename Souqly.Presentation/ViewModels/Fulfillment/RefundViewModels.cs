using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Fulfillment;

public class RefundViewModel
{
    public int Id { get; set; }
    public int PaymentId { get; set; }
    public int SellerOrderId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public RefundStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? AdminNote { get; set; }
}

public class CreateRefundViewModel
{
    [Range(1, int.MaxValue)]
    public int PaymentId { get; set; }

    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

public class ReviewRefundViewModel
{
    [Range(1, int.MaxValue)]
    public int RefundId { get; set; }

    [Required]
    public RefundStatus Status { get; set; }

    [StringLength(1000)]
    public string? AdminNote { get; set; }
}
