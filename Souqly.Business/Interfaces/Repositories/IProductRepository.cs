
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Business.Interfaces.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdWithDetailsAsync(int id);

    Task<IEnumerable<Product>> GetByStorefrontWithDetailsAsync(int storefrontId);

    Task<IEnumerable<Product>> GetPendingApprovalWithDetailsAsync();

    void Add(Product product);

    Task SaveAsync();
}
