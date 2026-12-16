namespace Souqly.Business.DTOs.Cart
{
    public class CartItemDto
    {
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public string? ProductImage { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
        public int StorefrontId { get; set; }
        public string? StorefrontName { get; set; }
        public int PrepDays { get; set; }
        public int AvailableStock { get; set; }
    }
}
