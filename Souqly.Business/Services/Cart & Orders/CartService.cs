using Souqly.Business.DTOs.Cart;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Cart___Orders
{
    public class CartService : ICartService
    {
        private readonly ICartRepository _cartRepository;

        public CartService(ICartRepository cartRepository)
        {
            _cartRepository = cartRepository;
        }

        public Task AddToCartAsync(Guid userId, AddToCartDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            return AddToCartAsync(userId, dto.ProductId, dto.Quantity);
        }

        public async Task AddToCartAsync(Guid userId, int productId, int quantity)
        {
            if (userId == Guid.Empty) throw new ArgumentException("Invalid user.");
            if (productId <= 0) throw new ArgumentException("Invalid product.");
            if (quantity <= 0) throw new ArgumentException("Invalid quantity.");

            var product = await _cartRepository.GetProductWithStorefrontAsync(productId);
            ValidateProductAvailability(product);

            var existingItem = await _cartRepository.GetCartItemAsync(userId, productId);
            var targetQuantity = (existingItem?.Quantity ?? 0) + quantity;

            if (targetQuantity > product!.Stock)
                throw new InvalidOperationException("Requested quantity exceeds available stock.");

            if (existingItem != null)
            {
                existingItem.Quantity = targetQuantity;
            }
            else
            {
                var cartItem = new CartItem
                {
                    UserId = userId,
                    ProductId = productId,
                    Quantity = quantity
                };
                _cartRepository.Add(cartItem);
            }

            await _cartRepository.SaveAsync();
        }

        public async Task ClearCartAsync(Guid userId)
        {
            if (userId == Guid.Empty) throw new ArgumentException("Invalid user.");
            await _cartRepository.DeleteCartItemsByUserIdAsync(userId);
        }

        public async Task<CartDto> GetCartAsync(Guid userId)
        {
            if (userId == Guid.Empty) throw new ArgumentException("Invalid user.");

            var items = await _cartRepository.GetCartItemsByUserIdAsync(userId);

            var cartItems = items.Select(item => new CartItemDto
            {
                CartItemId = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product.NameEn ?? item.Product.NameAr ?? $"Product #{item.ProductId}",
                ProductImage = item.Product.ProductImages.FirstOrDefault(img => img.IsMain)?.Path
                               ?? item.Product.ProductImages.FirstOrDefault()?.Path,
                Quantity = item.Quantity,
                UnitPrice = item.Product.Price,
                Subtotal = item.Product.Price * item.Quantity,
                StorefrontId = item.Product.StorefrontId,
                StorefrontName = item.Product.Storefront != null
                    ? (item.Product.Storefront.NameEn ?? item.Product.Storefront.NameAr)
                    : null,
                PrepDays = item.Product.PrepDays,
                AvailableStock = item.Product.Stock
            }).ToList();

            return new CartDto
            {
                Items = cartItems,
                TotalPrice = cartItems.Sum(item => item.Subtotal)
            };
        }

        public async Task RemoveFromCartAsync(Guid userId, int productId)
        {
            if (userId == Guid.Empty) throw new ArgumentException("Invalid user.");
            if (productId <= 0) throw new ArgumentException("Invalid product.");

            var cartItem = await _cartRepository.GetCartItemAsync(userId, productId);
            if (cartItem == null) return;

            _cartRepository.Delete(cartItem);
            await _cartRepository.SaveAsync();
        }

        public Task UpdateQuantityAsync(Guid userId, UpdateCartItemDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            return UpdateQuantityAsync(userId, dto.ProductId, dto.Quantity);
        }

        public async Task UpdateQuantityAsync(Guid userId, int productId, int quantity)
        {
            if (userId == Guid.Empty) throw new ArgumentException("Invalid user.");
            if (productId <= 0) throw new ArgumentException("Invalid product.");
            if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

            var cartItem = await _cartRepository.GetCartItemAsync(userId, productId);
            if (cartItem == null) throw new KeyNotFoundException("Cart item not found.");

            var product = cartItem.Product ?? await _cartRepository.GetProductWithStorefrontAsync(productId);
            ValidateProductAvailability(product);

            if (quantity > product!.Stock)
                throw new InvalidOperationException("Requested quantity exceeds available stock.");

            cartItem.Quantity = quantity;
            await _cartRepository.SaveAsync();
        }

        private static void ValidateProductAvailability(Domain.Entities.Catalog.Product? product)
        {
            if (product == null || product.IsDeleted || product.IsHidden || product.Status != ProductStatus.Approved)
                throw new InvalidOperationException("This product is not available for purchase.");

            if (product.Storefront == null || product.Storefront.IsDeleted ||
                !string.Equals(product.Storefront.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("This seller storefront is currently unavailable.");

            if (product.Stock <= 0)
                throw new InvalidOperationException("This product is out of stock.");
        }
    }
}
