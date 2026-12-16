using Souqly.Business.DTOs.Cart;
using System;
using System.Collections.Generic;
using System.Text;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface ICartService
    {
        Task AddToCartAsync(Guid userId, int productId, int quantity);
        Task AddToCartAsync(Guid userId, AddToCartDto dto);
        Task RemoveFromCartAsync(Guid userId, int productId);
        Task UpdateQuantityAsync(Guid userId, int productId, int quantity);
        Task UpdateQuantityAsync(Guid userId, UpdateCartItemDto dto);
        Task ClearCartAsync(Guid userId);
        Task<CartDto> GetCartAsync(Guid userId);
    }
}
