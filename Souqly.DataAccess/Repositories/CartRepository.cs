using Microsoft.EntityFrameworkCore;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Entities.Catalog;
using System;
using System.Collections.Generic;
using System.Text;

namespace Souqly.DataAccess.Repositories
{
    public class CartRepository : GenericRepository<CartItem, int>, ICartRepository
    {
        private readonly SouqlyDbContext _context;
        public CartRepository(SouqlyDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task DeleteCartItemsByUserIdAsync(Guid userId)
        {
            var cartItems = await _context.CartItems.Where(x => x.UserId == userId).ToListAsync();

            _context.CartItems.RemoveRange(cartItems);

            await _context.SaveChangesAsync();
        }

        public async Task<CartItem?> GetCartItemAsync(Guid userId, int productId)
        {
            return await _context.CartItems
                .Include(x => x.Product)
                .ThenInclude(p => p.Storefront)
                .FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);
        }

        public async Task<IEnumerable<CartItem>> GetCartItemsByUserIdAsync(Guid userId)
        {
            return await _context.CartItems
                .Include(x => x.Product)
                .ThenInclude(p => p.ProductImages)
                .Include(x => x.Product)
                .ThenInclude(p => p.Storefront)
                .Where(x => x.UserId == userId)
                .ToListAsync();
        }

        public async Task<Product?> GetProductWithStorefrontAsync(int productId)
        {
            return await _context.Products
                .Include(p => p.Storefront)
                .FirstOrDefaultAsync(p => p.Id == productId);
        }
    }
}
