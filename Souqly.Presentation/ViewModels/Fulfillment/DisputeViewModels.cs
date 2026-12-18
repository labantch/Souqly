using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Fulfillment;

public class DisputeViewModel
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public DisputeStatus Status { get; set; }
    public string? Resolution { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public class CreateDisputeViewModel
{
    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [Range(1, int.MaxValue)]
    public int? OrderItemId { get; set; }

    [StringLength(200)]
    public string? Reason { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }
}

public class ResolveDisputeViewModel
{
    [Range(1, int.MaxValue)]
    public int DisputeId { get; set; }

    [Required]
    public DisputeStatus Status { get; set; }

    [StringLength(2000)]
    public string? Resolution { get; set; }
}
