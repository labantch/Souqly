using Souqly.Domain.Entities.Catalog;
namespace Souqly.Domain.Entities.Orders;

public class CartItem
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Guid UserId { get; set; }
    public int Quantity { get; set; }

    public Product Product { get; set; } = null!;
    public object User { get; set; }
}
