using Souqly.DataAccess.Entities.Catalog;

namespace Souqly.DataAccess.Entities.Orders;

public class OrderItem
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int? ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public string ProductNameSnapshot { get; set; } = null!;
    public int PrepDaysSnapshot { get; set; }

    public SellerOrder SellerOrder { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
