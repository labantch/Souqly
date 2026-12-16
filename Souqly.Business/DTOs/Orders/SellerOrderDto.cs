using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Orders;

public class SellerOrderDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = null!;
    public int StorefrontId { get; set; }
    public int HubId { get; set; }
    public SellerOrderStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal CodBalance { get; set; }
    public decimal CommissionAmount { get; set; }
    public int PrepDays { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public ICollection<OrderItemDto> OrderItems { get; set; } = new List<OrderItemDto>();
}
