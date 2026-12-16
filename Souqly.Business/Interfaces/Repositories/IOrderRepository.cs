using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Business.Interfaces.Repositories;

public interface IOrderRepository
{
    Task ExecuteInTransactionAsync(Func<Task> action);
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action);
    Task<ParentOrder?> GetParentOrderWithDetailsAsync(int parentOrderId);
    Task<IReadOnlyList<ParentOrder>> GetCustomerParentOrdersAsync(Guid customerId);
    Task<IReadOnlyList<ParentOrder>> GetAllParentOrdersAsync();
    Task<SellerOrder?> GetSellerOrderWithDetailsAsync(int sellerOrderId);
    Task<IReadOnlyList<SellerOrder>> GetSellerOrdersBySellerUserIdAsync(Guid sellerUserId);
    Task<IReadOnlyList<OrderStatusHistory>> GetOrderStatusHistoriesBySellerOrderIdsAsync(IEnumerable<int> sellerOrderIds);
    Task<IReadOnlyList<CancellationRequest>> GetCancellationRequestsBySellerOrderIdsAsync(IEnumerable<int> sellerOrderIds);
    Task<bool> HasActiveCancellationRequestAsync(int sellerOrderId);
    Task<Hub?> GetActiveHubWithDetailsAsync(int hubId);
    Task<IReadOnlyList<Hub>> GetActiveHubsAsync();
    Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> productIds);
    Task<IReadOnlyList<ParentOrder>> GetExpiredAwaitingPaymentOrdersAsync(DateTime utcNow);
    Task SaveChangesAsync();
}
