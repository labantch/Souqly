using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Orders;

public class SellerOrderDto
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
    public ICollection<OrderItemDto> OrderItems { get; set; } = new List<OrderItemDto>();
    public ICollection<OrderStatusHistoryDto> StatusHistory { get; set; } = new List<OrderStatusHistoryDto>();
    public ICollection<CancellationRequestDto> CancellationRequests { get; set; } = new List<CancellationRequestDto>();
}
