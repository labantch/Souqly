using Microsoft.EntityFrameworkCore;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly SouqlyDbContext _context;

    public OrderRepository(SouqlyDbContext context)
    {
        _context = context;
    }

    public Task ExecuteInTransactionAsync(Func<Task> action) =>
        TransactionHelper.ExecuteInTransactionAsync(_context, action);

    public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action) =>
        TransactionHelper.ExecuteInTransactionAsync(_context, action);

    public async Task<ParentOrder?> GetParentOrderWithDetailsAsync(int parentOrderId)
    {
        return await _context.ParentOrders
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.OrderItems)
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.Storefront)
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.Hub)
            .FirstOrDefaultAsync(p => p.Id == parentOrderId);
    }

    public async Task<IReadOnlyList<ParentOrder>> GetCustomerParentOrdersAsync(Guid customerId)
    {
        return await _context.ParentOrders
            .AsNoTracking()
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.OrderItems)
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.Storefront)
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.Hub)
            .Where(p => p.CustomerId == customerId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ParentOrder>> GetAllParentOrdersAsync()
    {
        return await _context.ParentOrders
            .AsNoTracking()
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.Storefront)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<SellerOrder?> GetSellerOrderWithDetailsAsync(int sellerOrderId)
    {
        return await _context.SellerOrders
            .Include(so => so.ParentOrder)
                .ThenInclude(p => p.SellerOrders)
            .Include(so => so.Storefront)
            .Include(so => so.Hub)
                .ThenInclude(h => h.Holidays)
            .Include(so => so.OrderItems)
            .Include(so => so.CustomRequest)
            .FirstOrDefaultAsync(so => so.Id == sellerOrderId);
    }

    public async Task<IReadOnlyList<SellerOrder>> GetSellerOrdersBySellerUserIdAsync(Guid sellerUserId)
    {
        return await _context.SellerOrders
            .AsNoTracking()
            .Include(so => so.ParentOrder)
            .Include(so => so.Storefront)
            .Include(so => so.Hub)
            .Include(so => so.OrderItems)
            .Where(so => so.Storefront.SellerUserId == sellerUserId &&
                         so.Status != SellerOrderStatus.AwaitingPayment)
            .OrderByDescending(so => so.ParentOrder.CreatedAt)
            .ThenByDescending(so => so.Id)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<OrderStatusHistory>> GetOrderStatusHistoriesBySellerOrderIdsAsync(IEnumerable<int> sellerOrderIds)
    {
        var ids = sellerOrderIds.Distinct().ToList();
        if (ids.Count == 0)
            return Array.Empty<OrderStatusHistory>();

        return await _context.OrderStatusHistories
            .AsNoTracking()
            .Where(h => ids.Contains(h.SellerOrderId))
            .OrderBy(h => h.At)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CancellationRequest>> GetCancellationRequestsBySellerOrderIdsAsync(IEnumerable<int> sellerOrderIds)
    {
        var ids = sellerOrderIds.Distinct().ToList();
        if (ids.Count == 0)
            return Array.Empty<CancellationRequest>();

        return await _context.CancellationRequests
            .AsNoTracking()
            .Where(c => ids.Contains(c.SellerOrderId))
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public Task<bool> HasActiveCancellationRequestAsync(int sellerOrderId)
    {
        return _context.CancellationRequests
            .AsNoTracking()
            .AnyAsync(c => c.SellerOrderId == sellerOrderId &&
                           (c.Status == CancellationStatus.Pending || c.Status == CancellationStatus.Escalated));
    }

    public async Task<Hub?> GetActiveHubWithDetailsAsync(int hubId)
    {
        return await _context.Hubs
            .AsNoTracking()
            .Include(h => h.Holidays)
            .FirstOrDefaultAsync(h => h.Id == hubId && h.IsActive);
    }

    public async Task<IReadOnlyList<Hub>> GetActiveHubsAsync()
    {
        return await _context.Hubs
            .AsNoTracking()
            .Where(h => h.IsActive)
            .OrderBy(h => h.Id)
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

    public async Task<IReadOnlyList<ParentOrder>> GetExpiredAwaitingPaymentOrdersAsync(DateTime utcNow)
    {
        return await _context.ParentOrders
            .Include(p => p.SellerOrders)
                .ThenInclude(so => so.OrderItems)
            .Where(p => p.SellerOrders.Any(so =>
                so.Status == SellerOrderStatus.AwaitingPayment &&
                so.PaymentExpiresAt.HasValue &&
                so.PaymentExpiresAt.Value <= utcNow))
            .ToListAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
