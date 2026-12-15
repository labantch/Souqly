using Souqly.Business.DTOs.Catalog;

namespace Souqly.Business.Interfaces.Services;

public interface ICatalogDiscoveryService
{
    Task<PagedResultDto<ProductCardDto>> SearchProductsAsync(ProductFilterDto filter);

    Task<PublicProductDetailsDto?> GetPublicProductDetailsAsync(int productId);

    Task<PagedResultDto<ProductCardDto>> GetStorefrontProductsAsync(int storefrontId, int page = 1, int pageSize = 12);
}