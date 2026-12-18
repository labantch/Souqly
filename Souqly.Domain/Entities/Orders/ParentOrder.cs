using Souqly.Domain.Enums;

namespace Souqly.Domain.Entities.Orders;

public class ParentOrder
{
    public int Id { get; set; }
    public string Reference { get; set; } = null!;
    public decimal GrandTotal { get; set; }
    public ParentOrderStatus Status { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CustomerId { get; set; }

    public string ContactName { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;

    public ICollection<SellerOrder> SellerOrders { get; set; } = new List<SellerOrder>();
    public object Customer { get; set; }
}
