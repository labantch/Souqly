using Souqly.Business.DTOs.Cart;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.Orders;
using System.Globalization;
using System;
using System.Collections.Generic;
using System.Text;

namespace Souqly.Business.Services.Cart___Orders
{
    public class CartService : ICartService
    {
        private readonly ICartRepository _cartRepository;

        public CartService(ICartRepository cartRepository)
        {
            _cartRepository = cartRepository;
        }
        public async Task AddToCartAsync(Guid userId, int productId, int quantity)
        {
            if (quantity <= 0) throw new ArgumentException("Invalid quantity.");

            var existingItem = await _cartRepository.GetCartItemAsync(userId, productId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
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
            await _cartRepository.DeleteCartItemsByUserIdAsync(userId);
        }

        public async Task<CartDto> GetCartAsync(Guid userId)
        {
           var items = await _cartRepository.GetCartItemsByUserIdAsync(userId);

            var cartItems = items.Select(item => new CartItemDto
            {
                CartItemId = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product.NameEn,
                ProductImage = item.Product.ProductImages.FirstOrDefault(img => img.IsMain)?.Path,
                Quantity = item.Quantity,
                UnitPrice = item.Product.Price,
                Subtotal = item.Product.Price * item.Quantity,
                StorefrontId = item.Product.StorefrontId
            }
            ).ToList();

            return new CartDto
            {
                Items = cartItems,
                TotalPrice = cartItems.Sum(item => item.Subtotal)

            };


        }

        public async Task RemoveFromCartAsync(Guid userId, int productId)
        {
            var cartItem =  await _cartRepository.GetCartItemAsync(userId, productId);

            if (cartItem == null) return;

            _cartRepository.Delete(cartItem);

            await _cartRepository.SaveAsync();
        }

        public async Task UpdateQuantityAsync(Guid userId, int productId, int quantity)
        {
            if (quantity <= 0) throw new ArgumentException(nameof(quantity), "Quantity must be greater than zero.");

            var cartItem = await _cartRepository.GetCartItemAsync(userId, productId);

            if (cartItem == null) throw new KeyNotFoundException("Cart item not found.");

            cartItem.Quantity = quantity;

            await _cartRepository.SaveAsync();

        }
    }
}
