using Souqly.Business.Interfaces.Repositories;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Tests.Fakes;

public class InMemoryOrderTestStore
{
    public int NextId { get; set; } = 1;
    public List<Product> Products { get; } = new();
    public List<Storefront> Storefronts { get; } = new();
    public List<Hub> Hubs { get; } = new();
    public List<CartItem> CartItems { get; } = new();
    public List<ParentOrder> ParentOrders { get; } = new();
    public List<SellerOrder> SellerOrders { get; } = new();
    public List<IdempotencyKey> IdempotencyKeys { get; } = new();
    public List<OrderStatusHistory> OrderStatusHistories { get; } = new();
    public List<CancellationRequest> CancellationRequests { get; } = new();
    public List<CustomRequest> CustomRequests { get; } = new();
    public List<CustomRequestImage> CustomRequestImages { get; } = new();
    public HashSet<Guid> AdminUserIds { get; } = new();

    public void SyncLinks()
    {
        foreach (var so in SellerOrders)
        {
            if (so.Id == 0) so.Id = NextId++;
            so.Storefront = Storefronts.First(s => s.Id == so.StorefrontId);
            so.Hub = Hubs.First(h => h.Id == so.HubId);
            var parent = ParentOrders.First(p => p.Id == so.ParentOrderId);
            so.ParentOrder = parent;
            if (!parent.SellerOrders.Contains(so))
                parent.SellerOrders.Add(so);
        }

        foreach (var cr in CustomRequests)
        {
            if (cr.Id == 0) cr.Id = NextId++;
            cr.Storefront = Storefronts.First(s => s.Id == cr.StorefrontId);
            if (cr.ProductId.HasValue)
                cr.Product = Products.FirstOrDefault(p => p.Id == cr.ProductId.Value);
        }

        foreach (var img in CustomRequestImages)
        {
            if (img.Id == 0) img.Id = NextId++;
            var cr = CustomRequests.First(c => c.Id == img.CustomRequestId);
            if (!cr.CustomRequestImages.Contains(img))
                cr.CustomRequestImages.Add(img);
        }
    }
}

public class InMemoryCartRepository(InMemoryOrderTestStore store) : ICartRepository
{
    public void Add(CartItem entity)
    {
        if (entity.Id == 0) entity.Id = store.NextId++;
        entity.Product = store.Products.First(p => p.Id == entity.ProductId);
        store.CartItems.Add(entity);
    }

    public void Delete(CartItem entity) => store.CartItems.Remove(entity);

    public Task DeleteCartItemsByUserIdAsync(Guid userId)
    {
        store.CartItems.RemoveAll(c => c.UserId == userId);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<CartItem>> GetAllAsync() =>
        Task.FromResult<IEnumerable<CartItem>>(store.CartItems.ToList());

    public Task<CartItem?> GetByIdAsync(int id) =>
        Task.FromResult(store.CartItems.FirstOrDefault(c => c.Id == id));

    public Task<CartItem?> GetCartItemAsync(Guid userId, int productId) =>
        Task.FromResult(store.CartItems.FirstOrDefault(c => c.UserId == userId && c.ProductId == productId));

    public Task<IEnumerable<CartItem>> GetCartItemsByUserIdAsync(Guid userId)
    {
        var items = store.CartItems.Where(c => c.UserId == userId).ToList();
        foreach (var item in items)
        {
            item.Product = store.Products.First(p => p.Id == item.ProductId);
            item.Product.Storefront = store.Storefronts.First(s => s.Id == item.Product.StorefrontId);
        }
        return Task.FromResult<IEnumerable<CartItem>>(items);
    }

    public Task<Product?> GetProductWithStorefrontAsync(int productId)
    {
        var p = store.Products.FirstOrDefault(x => x.Id == productId);
        if (p != null)
            p.Storefront = store.Storefronts.First(s => s.Id == p.StorefrontId);
        return Task.FromResult(p);
    }

    public Task SaveAsync() => Task.CompletedTask;
    public void Update(CartItem entity) { }
}

public class InMemoryGenericRepository<T, TKey>(InMemoryOrderTestStore store, IList<T> list, Func<T, TKey> getKey, Action<T>? onAdd = null)
    : IGenericRepository<T, TKey>
    where T : class
    where TKey : notnull
{
    public void Add(T entity)
    {
        onAdd?.Invoke(entity);
        list.Add(entity);
        store.SyncLinks();
    }

    public void Delete(T entity) => list.Remove(entity);
    public Task<IEnumerable<T>> GetAllAsync() => Task.FromResult<IEnumerable<T>>(list.ToList());
    public Task<T?> GetByIdAsync(TKey id) => Task.FromResult(list.FirstOrDefault(x => EqualityComparer<TKey>.Default.Equals(getKey(x), id)));
    public Task SaveAsync() { store.SyncLinks(); return Task.CompletedTask; }
    public void Update(T entity) => store.SyncLinks();
}

public class InMemoryOrderRepository(InMemoryOrderTestStore store) : IOrderRepository
{
    public Task ExecuteInTransactionAsync(Func<Task> action) => action();
    public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action) => action();

    public Task<ParentOrder?> GetParentOrderWithDetailsAsync(int parentOrderId)
    {
        store.SyncLinks();
        return Task.FromResult(store.ParentOrders.FirstOrDefault(p => p.Id == parentOrderId));
    }

    public Task<IReadOnlyList<ParentOrder>> GetCustomerParentOrdersAsync(Guid customerId)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<ParentOrder>>(store.ParentOrders.Where(p => p.CustomerId == customerId).ToList());
    }

    public Task<IReadOnlyList<ParentOrder>> GetAllParentOrdersAsync()
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<ParentOrder>>(store.ParentOrders.ToList());
    }

    public Task<SellerOrder?> GetSellerOrderWithDetailsAsync(int sellerOrderId)
    {
        store.SyncLinks();
        return Task.FromResult(store.SellerOrders.FirstOrDefault(s => s.Id == sellerOrderId));
    }

    public Task<IReadOnlyList<SellerOrder>> GetSellerOrdersBySellerUserIdAsync(Guid sellerUserId)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<SellerOrder>>(store.SellerOrders
            .Where(s => s.Storefront.SellerUserId == sellerUserId && s.Status != SellerOrderStatus.AwaitingPayment)
            .ToList());
    }

    public Task<IReadOnlyList<OrderStatusHistory>> GetOrderStatusHistoriesBySellerOrderIdsAsync(IEnumerable<int> sellerOrderIds)
    {
        var ids = sellerOrderIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<OrderStatusHistory>>(store.OrderStatusHistories.Where(h => ids.Contains(h.SellerOrderId)).ToList());
    }

    public Task<IReadOnlyList<CancellationRequest>> GetCancellationRequestsBySellerOrderIdsAsync(IEnumerable<int> sellerOrderIds)
    {
        var ids = sellerOrderIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<CancellationRequest>>(store.CancellationRequests.Where(c => ids.Contains(c.SellerOrderId)).ToList());
    }

    public Task<bool> HasActiveCancellationRequestAsync(int sellerOrderId) =>
        Task.FromResult(store.CancellationRequests.Any(c =>
            c.SellerOrderId == sellerOrderId &&
            (c.Status == CancellationStatus.Pending || c.Status == CancellationStatus.Escalated)));

    public Task<Hub?> GetActiveHubWithDetailsAsync(int hubId) =>
        Task.FromResult(store.Hubs.FirstOrDefault(h => h.Id == hubId && h.IsActive));

    public Task<IReadOnlyList<Hub>> GetActiveHubsAsync() =>
        Task.FromResult<IReadOnlyList<Hub>>(store.Hubs.Where(h => h.IsActive).ToList());

    public Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<Product>>(store.Products.Where(p => ids.Contains(p.Id)).ToList());
    }

    public Task<IReadOnlyList<ParentOrder>> GetExpiredAwaitingPaymentOrdersAsync(DateTime utcNow)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<ParentOrder>>(store.ParentOrders
            .Where(p => p.SellerOrders.Any(so => so.Status == SellerOrderStatus.AwaitingPayment && so.PaymentExpiresAt <= utcNow))
            .ToList());
    }

    public Task SaveChangesAsync() { store.SyncLinks(); return Task.CompletedTask; }
}

public class InMemoryCancellationRepository(InMemoryOrderTestStore store) : ICancellationRepository
{
    public Task ExecuteInTransactionAsync(Func<Task> action) => action();

    public Task<CancellationRequest?> GetByIdWithOrderAsync(int cancellationRequestId)
    {
        store.SyncLinks();
        var req = store.CancellationRequests.FirstOrDefault(c => c.Id == cancellationRequestId);
        if (req != null)
            req.SellerOrder = store.SellerOrders.First(s => s.Id == req.SellerOrderId);
        return Task.FromResult(req);
    }

    public Task<SellerOrder?> GetSellerOrderWithOrderAndItemsAsync(int sellerOrderId)
    {
        store.SyncLinks();
        return Task.FromResult(store.SellerOrders.FirstOrDefault(s => s.Id == sellerOrderId));
    }

    public Task<bool> HasActiveRequestAsync(int sellerOrderId) =>
        Task.FromResult(store.CancellationRequests.Any(c =>
            c.SellerOrderId == sellerOrderId &&
            (c.Status == CancellationStatus.Pending || c.Status == CancellationStatus.Escalated)));

    public Task<bool> IsAdministratorAsync(Guid userId) =>
        Task.FromResult(store.AdminUserIds.Contains(userId));

    public Task<IReadOnlyList<CancellationRequest>> GetBySellerUserIdAsync(Guid sellerUserId)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<CancellationRequest>>(store.CancellationRequests
            .Where(c => store.SellerOrders.First(s => s.Id == c.SellerOrderId).Storefront.SellerUserId == sellerUserId)
            .ToList());
    }

    public Task<IReadOnlyList<CancellationRequest>> GetByCustomerIdAsync(Guid customerId)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<CancellationRequest>>(store.CancellationRequests
            .Where(c => c.RequestedByUserId == customerId)
            .ToList());
    }

    public Task<IReadOnlyList<CancellationRequest>> GetEscalatedRequestsAsync()
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<CancellationRequest>>(store.CancellationRequests
            .Where(c => c.Status == CancellationStatus.Escalated)
            .ToList());
    }

    public Task<IReadOnlyList<CancellationRequest>> GetTimedOutPendingRequestsAsync(DateTime cutoffUtc) =>
        Task.FromResult<IReadOnlyList<CancellationRequest>>(store.CancellationRequests
            .Where(c => c.Status == CancellationStatus.Pending && c.CreatedAt <= cutoffUtc)
            .ToList());

    public Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<Product>>(store.Products.Where(p => ids.Contains(p.Id)).ToList());
    }

    public void AddCancellationRequest(CancellationRequest request)
    {
        if (request.Id == 0) request.Id = store.NextId++;
        request.SellerOrder = store.SellerOrders.First(s => s.Id == request.SellerOrderId);
        store.CancellationRequests.Add(request);
    }

    public void AddStatusHistory(OrderStatusHistory history)
    {
        if (history.Id == 0) history.Id = store.NextId++;
        store.OrderStatusHistories.Add(history);
    }

    public Task SaveChangesAsync() { store.SyncLinks(); return Task.CompletedTask; }
}

public class InMemoryCustomRequestRepository(InMemoryOrderTestStore store) : ICustomRequestRepository
{
    public Task ExecuteInTransactionAsync(Func<Task> action) => action();
    public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action) => action();

    public Task<CustomRequest?> GetByIdWithDetailsAsync(int customRequestId)
    {
        store.SyncLinks();
        return Task.FromResult(store.CustomRequests.FirstOrDefault(c => c.Id == customRequestId));
    }

    public Task<IReadOnlyList<CustomRequest>> GetByCustomerIdAsync(Guid customerId)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<CustomRequest>>(store.CustomRequests.Where(c => c.CustomerId == customerId).ToList());
    }

    public Task<IReadOnlyList<CustomRequest>> GetBySellerUserIdAsync(Guid sellerUserId)
    {
        store.SyncLinks();
        return Task.FromResult<IReadOnlyList<CustomRequest>>(store.CustomRequests.Where(c => c.Storefront.SellerUserId == sellerUserId).ToList());
    }

    public Task<Storefront?> GetStorefrontByIdAsync(int storefrontId) =>
        Task.FromResult(store.Storefronts.FirstOrDefault(s => s.Id == storefrontId && !s.IsDeleted));

    public Task<Product?> GetProductWithStorefrontAsync(int productId)
    {
        var p = store.Products.FirstOrDefault(x => x.Id == productId && !x.IsDeleted);
        if (p != null)
            p.Storefront = store.Storefronts.First(s => s.Id == p.StorefrontId);
        return Task.FromResult(p);
    }

    public Task<SellerOrder?> GetConvertedSellerOrderAsync(int customRequestId) =>
        Task.FromResult(store.SellerOrders.FirstOrDefault(s => s.CustomRequestId == customRequestId));

    public Task<IReadOnlyList<CustomRequest>> GetOverdueRequestsAsync(DateTime utcNow) =>
        Task.FromResult<IReadOnlyList<CustomRequest>>(store.CustomRequests
            .Where(cr =>
                (cr.Status == CustomRequestStatus.Submitted && cr.ResponseDueAt <= utcNow) ||
                (cr.Status == CustomRequestStatus.Quoted && cr.QuoteValidUntil <= utcNow))
            .ToList());

    public Task<Hub?> GetActiveHubWithDetailsAsync(int hubId) =>
        Task.FromResult(store.Hubs.FirstOrDefault(h => h.Id == hubId && h.IsActive));

    public Task SaveChangesAsync() { store.SyncLinks(); return Task.CompletedTask; }
}
