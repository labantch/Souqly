using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Orders;

public class OrderDetailViewModel
{
    public int Id { get; set; }
    public string Reference { get; set; } = null!;
    public decimal GrandTotal { get; set; }
    public ParentOrderStatus Status { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SellerOrderDetailViewModel> SellerOrders { get; set; } = new();
    public bool HasAwaitingPayment => SellerOrders.Any(so => so.Status == SellerOrderStatus.AwaitingPayment);
}

public class SellerOrderDetailViewModel
{
    public int Id { get; set; }
    public int ParentOrderId { get; set; }
    public string Reference { get; set; } = null!;
    public int StorefrontId { get; set; }
    public string? StorefrontName { get; set; }
    public int HubId { get; set; }
    public string? HubName { get; set; }
    public int? CustomRequestId { get; set; }
    public SellerOrderStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal CodBalance { get; set; }
    public decimal CommissionAmount { get; set; }
    public int PrepDays { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime? HandInDate { get; set; }
    public DateTime? LateFlaggedAt { get; set; }
    public DateTime? PaymentExpiresAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? SellerCourierName { get; set; }
    public string? SellerTrackingRef { get; set; }
    public List<OrderItemDetailViewModel> OrderItems { get; set; } = new();
    public List<OrderStatusHistoryViewModel> StatusHistory { get; set; } = new();
    public List<CancellationRequestItemViewModel> CancellationRequests { get; set; } = new();

    public bool HasActiveCancellation => CancellationRequests.Any(c =>
        c.Status == CancellationStatus.Pending || c.Status == CancellationStatus.Escalated);

    public bool CanOneClickCancel => Status == SellerOrderStatus.Pending;

    public bool CanRequestCancellation =>
        (Status == SellerOrderStatus.Accepted || Status == SellerOrderStatus.Processing) && !HasActiveCancellation;
}

public class OrderItemDetailViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => UnitPrice * Quantity;
}

public class OrderStatusHistoryViewModel
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public string FromStatus { get; set; } = null!;
    public string ToStatus { get; set; } = null!;
    public string? Reason { get; set; }
    public DateTime At { get; set; }
}

public class CancellationRequestItemViewModel
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int ParentOrderId { get; set; }
    public string? SellerOrderReference { get; set; }
    public SellerOrderStatus? SellerOrderStatus { get; set; }
    public string? Reason { get; set; }
    public CancellationStatus Status { get; set; }
    public string? DecisionReason { get; set; }
    public string? RestockOutcome { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
}

public class CancellationFollowUpViewModel
{
    [Range(1, int.MaxValue)]
    public int CancellationRequestId { get; set; }

    [Range(1, int.MaxValue)]
    public int ParentOrderId { get; set; }
}

public class CancellationDecisionViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [StringLength(500, ErrorMessage = "Decision reason cannot exceed 500 characters.")]
    public string? DecisionReason { get; set; }

    [StringLength(30)]
    public string RestockOutcome { get; set; } = "Restocked";
}

public class SellerRejectOrderViewModel
{
    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters.")]
    public string? Reason { get; set; }
}

public class SellerOrderStatusUpdateViewModel
{
    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [Required]
    public SellerOrderStatus NewStatus { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

public class SellerFulfillmentUpdateViewModel
{
    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [StringLength(100, ErrorMessage = "Courier name cannot exceed 100 characters.")]
    public string? SellerCourierName { get; set; }

    [StringLength(100, ErrorMessage = "Tracking reference cannot exceed 100 characters.")]
    public string? SellerTrackingRef { get; set; }
}

public class ConfirmOnlinePaymentViewModel
{
    [Range(1, int.MaxValue)]
    public int OrderId { get; set; }
}
