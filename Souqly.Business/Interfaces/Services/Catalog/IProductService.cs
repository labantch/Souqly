using Souqly.Business.DTOs.Products;

namespace Souqly.Business.Interfaces.Services.Catalog;

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetByStorefrontAsync(int storefrontId);

    Task<IEnumerable<ProductDto>> GetPendingApprovalAsync();

    Task<ProductDto?> GetByIdAsync(int id);

    Task<int> CreateAsync(CreateProductDto dto, string webRootPath);

    Task UpdateAsync(UpdateProductDto dto, string webRootPath);

    Task SubmitForApprovalAsync(int productId, int storefrontId);

    Task ApproveAsync(int productId, Guid adminId);

    Task RejectAsync(int productId, Guid adminId, string rejectReason);

    Task SetHiddenAsync(int productId, Guid adminId, bool isHidden);
}