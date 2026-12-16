using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Business.Interfaces.Repositories;

public interface ICancellationRepository
{
    Task ExecuteInTransactionAsync(Func<Task> action);
    Task<CancellationRequest?> GetByIdWithOrderAsync(int cancellationRequestId);
    Task<SellerOrder?> GetSellerOrderWithOrderAndItemsAsync(int sellerOrderId);
    Task<bool> HasActiveRequestAsync(int sellerOrderId);
    Task<bool> IsAdministratorAsync(Guid userId);
    Task<IReadOnlyList<CancellationRequest>> GetBySellerUserIdAsync(Guid sellerUserId);
    Task<IReadOnlyList<CancellationRequest>> GetByCustomerIdAsync(Guid customerId);
    Task<IReadOnlyList<CancellationRequest>> GetEscalatedRequestsAsync();
    Task<IReadOnlyList<CancellationRequest>> GetTimedOutPendingRequestsAsync(DateTime cutoffUtc);
    Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> productIds);
    void AddCancellationRequest(CancellationRequest request);
    void AddStatusHistory(OrderStatusHistory history);
    Task SaveChangesAsync();
}
