using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Fulfillment;

public class PaymentInitiateViewModel
{
    [Range(1, int.MaxValue)]
    public int ParentOrderId { get; set; }

    [Required]
    public PaymentMethod PaymentMethod { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
}

public class PaymentResultViewModel
{
    public int ParentOrderId { get; set; }
    public string? TransactionId { get; set; }
    public PaymentStatus Status { get; set; }
    public decimal Amount { get; set; }
    public string? Message { get; set; }
    public bool Success => Status == PaymentStatus.Paid;
}

public class PaymentListViewModel
{
    public int Id { get; set; }
    public int ParentOrderId { get; set; }
    public string OrderReference { get; set; } = null!;
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}
