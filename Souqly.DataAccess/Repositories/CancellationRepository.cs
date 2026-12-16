using Microsoft.EntityFrameworkCore;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Repositories;

public class CancellationRepository : ICancellationRepository
{
    private readonly SouqlyDbContext _context;

    public CancellationRepository(SouqlyDbContext context)
    {
        _context = context;
    }

    public Task ExecuteInTransactionAsync(Func<Task> action) =>
        TransactionHelper.ExecuteInTransactionAsync(_context, action);

    public async Task<CancellationRequest?> GetByIdWithOrderAsync(int cancellationRequestId)
    {
        return await _context.CancellationRequests
            .Include(c => c.SellerOrder)
                .ThenInclude(so => so.ParentOrder)
                    .ThenInclude(po => po.SellerOrders)
            .Include(c => c.SellerOrder)
                .ThenInclude(so => so.Storefront)
            .Include(c => c.SellerOrder)
                .ThenInclude(so => so.OrderItems)
            .FirstOrDefaultAsync(c => c.Id == cancellationRequestId);
    }

    public async Task<SellerOrder?> GetSellerOrderWithOrderAndItemsAsync(int sellerOrderId)
    {
        return await _context.SellerOrders
            .Include(so => so.ParentOrder)
                .ThenInclude(po => po.SellerOrders)
            .Include(so => so.Storefront)
            .Include(so => so.OrderItems)
            .FirstOrDefaultAsync(so => so.Id == sellerOrderId);
    }

    public Task<bool> HasActiveRequestAsync(int sellerOrderId)
    {
        return _context.CancellationRequests
            .AsNoTracking()
            .AnyAsync(c => c.SellerOrderId == sellerOrderId &&
                           (c.Status == CancellationStatus.Pending || c.Status == CancellationStatus.Escalated));
    }

    public Task<bool> IsAdministratorAsync(Guid userId)
    {
        return (from ur in _context.UserRoles
                join r in _context.Roles on ur.RoleId equals r.Id
                where ur.UserId == userId && (r.Name == "Admin" || r.Name == "Administrator")
                select ur.UserId).AnyAsync();
    }

    public async Task<IReadOnlyList<CancellationRequest>> GetBySellerUserIdAsync(Guid sellerUserId)
    {
        return await _context.CancellationRequests
            .AsNoTracking()
            .Include(c => c.SellerOrder)
                .ThenInclude(so => so.Storefront)
            .Where(c => c.SellerOrder.Storefront.SellerUserId == sellerUserId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CancellationRequest>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _context.CancellationRequests
            .AsNoTracking()
            .Include(c => c.SellerOrder)
            .Where(c => c.RequestedByUserId == customerId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CancellationRequest>> GetEscalatedRequestsAsync()
    {
        return await _context.CancellationRequests
            .AsNoTracking()
            .Include(c => c.SellerOrder)
                .ThenInclude(so => so.Storefront)
            .Where(c => c.Status == CancellationStatus.Escalated)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CancellationRequest>> GetTimedOutPendingRequestsAsync(DateTime cutoffUtc)
    {
        return await _context.CancellationRequests
            .Where(c => c.Status == CancellationStatus.Pending && c.CreatedAt <= cutoffUtc)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
            return Array.Empty<Product>();

        return await _context.Products
            .Where(p => ids.Contains(p.Id))
            .ToListAsync();
    }

    public void AddCancellationRequest(CancellationRequest request) =>
        _context.CancellationRequests.Add(request);

    public void AddStatusHistory(OrderStatusHistory history) =>
        _context.OrderStatusHistories.Add(history);

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
