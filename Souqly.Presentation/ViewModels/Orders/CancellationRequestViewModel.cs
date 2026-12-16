using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Orders;

public class CancellationRequestViewModel
{
    public int SellerOrderId { get; set; }
    public int ParentOrderId { get; set; }
    public string? OrderReference { get; set; }
    public SellerOrderStatus SellerOrderStatus { get; set; }

    [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters.")]
    public string? Reason { get; set; }

    public bool IsOneClickPendingCancel => SellerOrderStatus == SellerOrderStatus.Pending;
}
