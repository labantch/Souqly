using System.ComponentModel.DataAnnotations;

namespace Souqly.Presentation.ViewModels.Cart;

public class AddToCartViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Invalid product.")]
    public int ProductId { get; set; }

    [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
    public int Quantity { get; set; } = 1;
}

public class UpdateCartItemViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Invalid product.")]
    public int ProductId { get; set; }

    [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
    public int Quantity { get; set; }
}

public class RemoveCartItemViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Invalid product.")]
    public int ProductId { get; set; }
}
