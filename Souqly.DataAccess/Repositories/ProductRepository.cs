
using Microsoft.EntityFrameworkCore;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly SouqlyDbContext _context;

    public ProductRepository(SouqlyDbContext context)
    {
        _context = context;
    }

    public async Task<Product?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.Products
            .Include(p => p.ProductImages)
            .Include(p => p.ProductAttributes)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
    }

    public async Task<IEnumerable<Product>> GetByStorefrontWithDetailsAsync(int storefrontId)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.ProductImages)
            .Include(p => p.ProductAttributes)
            .Where(p => p.StorefrontId == storefrontId && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Product>> GetPendingApprovalWithDetailsAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.ProductImages)
            .Include(p => p.ProductAttributes)
            .Where(p => p.Status == ProductStatus.PendingApproval && !p.IsDeleted)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync();
    }

    public void Add(Product product)
    {
        _context.Products.Add(product);
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}
