using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Orders;

public class OrderDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = null!;
    public decimal GrandTotal { get; set; }
    public ParentOrderStatus Status { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<SellerOrderDto> SellerOrders { get; set; } = new List<SellerOrderDto>();
}
