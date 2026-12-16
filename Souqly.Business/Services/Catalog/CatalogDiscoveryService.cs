using Souqly.Business.DTOs.Catalog;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Business.Services.Catalog;

public class CatalogDiscoveryService : ICatalogDiscoveryService
{
    private readonly ICatalogDiscoveryRepository _repository;

    public CatalogDiscoveryService(ICatalogDiscoveryRepository repository)
    {
        _repository = repository;
    }

    public Task<PagedResultDto<ProductCardDto>> SearchProductsAsync(ProductFilterDto filter)
        => _repository.SearchProductsAsync(filter);

    public Task<PublicProductDetailsDto?> GetPublicProductDetailsAsync(int productId)
        => _repository.GetPublicProductDetailsAsync(productId);

    public Task<PagedResultDto<ProductCardDto>> GetStorefrontProductsAsync(int storefrontId, int page = 1, int pageSize = 12)
        => _repository.GetStorefrontProductsAsync(storefrontId, page, pageSize);
}