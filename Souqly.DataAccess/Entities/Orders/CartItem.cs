using Souqly.DataAccess.Entities.Catalog;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Entities.Orders;

public class CartItem
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Guid UserId { get; set; }
    public int Quantity { get; set; }

    public Product Product { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
