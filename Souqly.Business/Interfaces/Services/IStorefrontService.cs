using Souqly.Business.DTOs.Storefronts;

namespace Souqly.Business.Interfaces.Services;

public interface IStorefrontService
{
    Task<StorefrontDto?> GetByIdAsync(int id);

    Task<StorefrontDto?> GetBySellerUserIdAsync(Guid sellerUserId);

    Task UpdateAsync(UpdateStorefrontDto dto, Guid sellerUserId, string webRootPath);
}