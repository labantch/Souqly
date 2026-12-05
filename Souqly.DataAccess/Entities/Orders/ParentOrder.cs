using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Enums;

namespace Souqly.DataAccess.Entities.Orders;

public class ParentOrder
{
    public int Id { get; set; }
    public string Reference { get; set; } = null!;
    public decimal GrandTotal { get; set; }
    public ParentOrderStatus Status { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CustomerId { get; set; }

    public ApplicationUser Customer { get; set; } = null!;
    public ICollection<SellerOrder> SellerOrders { get; set; } = new List<SellerOrder>();

}
