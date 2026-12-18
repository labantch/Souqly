using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Fulfillment;

public class ReturnRequestViewModel
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int OrderItemId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public ReturnRequestStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public decimal RefundAmount { get; set; }
}

public class CreateReturnRequestViewModel
{
    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [Range(1, int.MaxValue)]
    public int OrderItemId { get; set; }

    [Range(1, int.MaxValue)]
    public int ShipmentId { get; set; }

    [StringLength(200)]
    public string? Reason { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }
}

public class ReviewReturnRequestViewModel
{
    [Range(1, int.MaxValue)]
    public int ReturnRequestId { get; set; }

    [Required]
    public ReturnRequestStatus Status { get; set; }

    [StringLength(500)]
    public string? RejectionReason { get; set; }

    [Range(1, int.MaxValue)]
    public int? ReturnShipmentId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal RefundAmount { get; set; }
}

public class UploadReturnPhotoViewModel
{
    [Range(1, int.MaxValue)]
    public int ReturnRequestId { get; set; }

    [StringLength(500)]
    public string? Caption { get; set; }
}
