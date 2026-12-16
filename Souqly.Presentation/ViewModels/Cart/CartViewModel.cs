namespace Souqly.Presentation.ViewModels.Cart;

public class CartViewModel
{
    public List<CartItemViewModel> Items { get; set; } = new();
    public decimal TotalPrice { get; set; }
    public bool IsEmpty => !Items.Any();
}
