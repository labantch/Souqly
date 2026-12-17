using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Business.Interfaces.Repositories;

public interface ICustomRequestRepository
{
    Task ExecuteInTransactionAsync(Func<Task> action);
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action);
    Task<CustomRequest?> GetByIdWithDetailsAsync(int customRequestId);
    Task<IReadOnlyList<CustomRequest>> GetByCustomerIdAsync(Guid customerId);
    Task<IReadOnlyList<CustomRequest>> GetBySellerUserIdAsync(Guid sellerUserId);
    Task<Storefront?> GetStorefrontByIdAsync(int storefrontId);
    Task<Product?> GetProductWithStorefrontAsync(int productId);
    Task<SellerOrder?> GetConvertedSellerOrderAsync(int customRequestId);
    Task<IReadOnlyList<CustomRequest>> GetOverdueRequestsAsync(DateTime utcNow);
    Task<Hub?> GetActiveHubWithDetailsAsync(int hubId);
    Task SaveChangesAsync();
}
