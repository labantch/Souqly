using Souqly.Business.DTOs.Storefronts;

namespace Souqly.Business.Interfaces.Services.Catalog;

public interface IStorefrontService
{
    Task<StorefrontDto?> GetByIdAsync(int id);

    Task<StorefrontDto?> GetBySellerUserIdAsync(Guid sellerUserId);

    Task<StorefrontDto> EnsureForSellerAsync(Guid sellerUserId, string? preferredName = null);

    Task UpdateAsync(UpdateStorefrontDto dto, Guid sellerUserId, string webRootPath);
}