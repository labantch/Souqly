using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Orders;

public class CheckoutViewModel
{
    public List<CartItemViewModel> CartItems { get; set; } = new();
    public List<CheckoutStorefrontGroupViewModel> StorefrontGroups { get; set; } = new();
    public List<HubOptionViewModel> AvailableHubs { get; set; } = new();

    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal CommissionRate { get; set; } = 0.10m;
    public decimal DepositAmount { get; set; }
    public decimal Total { get; set; }

    [Required]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Online;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a hub.")]
    public int HubId { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(30)]
    [RegularExpression(Account.Msg.PhonePattern, ErrorMessage = Account.Msg.Phone)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Delivery address is required.")]
    [StringLength(500, MinimumLength = 10)]
    public string Address { get; set; } = string.Empty;

    [Required]
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString();

    public string? PaymentMethodDescription =>
        PaymentMethod == PaymentMethod.Online ? "Online Payment" : "Cash on Delivery (with 20% online deposit)";
}

public class CheckoutStorefrontGroupViewModel
{
    public int StorefrontId { get; set; }
    public string StorefrontName { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal CodBalance { get; set; }
    public int MaxPrepDays { get; set; }
    public DateTime EstimatedDeliveryStart { get; set; }
    public DateTime EstimatedDeliveryEnd { get; set; }
    public List<CartItemViewModel> Items { get; set; } = new();
}

public class HubOptionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CartItemViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => UnitPrice * Quantity;
}
