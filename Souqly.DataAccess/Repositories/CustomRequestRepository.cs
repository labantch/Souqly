using Microsoft.EntityFrameworkCore;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Repositories;

public class CustomRequestRepository : ICustomRequestRepository
{
    private readonly SouqlyDbContext _context;

    public CustomRequestRepository(SouqlyDbContext context)
    {
        _context = context;
    }

    public Task ExecuteInTransactionAsync(Func<Task> action) =>
        TransactionHelper.ExecuteInTransactionAsync(_context, action);

    public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action) =>
        TransactionHelper.ExecuteInTransactionAsync(_context, action);

    public async Task<CustomRequest?> GetByIdWithDetailsAsync(int customRequestId)
    {
        return await _context.CustomRequests
            .Include(cr => cr.CustomRequestImages)
            .Include(cr => cr.Storefront)
            .Include(cr => cr.Product)
            .FirstOrDefaultAsync(cr => cr.Id == customRequestId);
    }

    public async Task<IReadOnlyList<CustomRequest>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _context.CustomRequests
            .AsNoTracking()
            .Include(cr => cr.CustomRequestImages)
            .Include(cr => cr.Storefront)
            .Include(cr => cr.Product)
            .Where(cr => cr.CustomerId == customerId)
            .OrderByDescending(cr => cr.SubmittedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CustomRequest>> GetBySellerUserIdAsync(Guid sellerUserId)
    {
        return await _context.CustomRequests
            .AsNoTracking()
            .Include(cr => cr.CustomRequestImages)
            .Include(cr => cr.Storefront)
            .Include(cr => cr.Product)
            .Where(cr => cr.Storefront.SellerUserId == sellerUserId)
            .OrderByDescending(cr => cr.SubmittedAt)
            .ToListAsync();
    }

    public async Task<Storefront?> GetStorefrontByIdAsync(int storefrontId)
    {
        return await _context.Storefronts
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == storefrontId && !s.IsDeleted);
    }

    public async Task<Product?> GetProductWithStorefrontAsync(int productId)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Storefront)
            .FirstOrDefaultAsync(p => p.Id == productId && !p.IsDeleted);
    }

    public async Task<SellerOrder?> GetConvertedSellerOrderAsync(int customRequestId)
    {
        return await _context.SellerOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(so => so.CustomRequestId == customRequestId);
    }

    public async Task<IReadOnlyList<CustomRequest>> GetOverdueRequestsAsync(DateTime utcNow)
    {
        return await _context.CustomRequests
            .Where(cr =>
                (cr.Status == CustomRequestStatus.Submitted && cr.ResponseDueAt <= utcNow) ||
                (cr.Status == CustomRequestStatus.Quoted && cr.QuoteValidUntil.HasValue && cr.QuoteValidUntil.Value <= utcNow))
            .ToListAsync();
    }

    public async Task<Hub?> GetActiveHubWithDetailsAsync(int hubId)
    {
        return await _context.Hubs
            .AsNoTracking()
            .Include(h => h.Holidays)
            .FirstOrDefaultAsync(h => h.Id == hubId && h.IsActive);
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
