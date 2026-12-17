using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Orders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Souqly.Business.Interfaces.Repositories
{
    public interface ICartRepository : IGenericRepository<CartItem, int>
    {
        Task<CartItem?> GetCartItemAsync(Guid userId, int productId);
        Task DeleteCartItemsByUserIdAsync(Guid userId);
        Task<IEnumerable<CartItem>> GetCartItemsByUserIdAsync(Guid userId);
        Task<Product?> GetProductWithStorefrontAsync(int productId);
    }
}
