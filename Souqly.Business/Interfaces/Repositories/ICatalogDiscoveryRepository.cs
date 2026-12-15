using Souqly.Business.DTOs.Catalog;

namespace Souqly.Business.Interfaces.Repositories;

public interface ICatalogDiscoveryRepository
{
    Task<PagedResultDto<ProductCardDto>> SearchProductsAsync(ProductFilterDto filter);
    Task<PublicProductDetailsDto?> GetPublicProductDetailsAsync(int productId);
    Task<PagedResultDto<ProductCardDto>> GetStorefrontProductsAsync(int storefrontId, int page = 1, int pageSize = 12);
}