using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Orders;

public class CreateOrderDto
{
    public PaymentMethod PaymentMethod { get; set; }
    public int HubId { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal DepositAmount { get; set; }
    public string IdempotencyKey { get; set; } = null!;
    public string ContactName { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
}
