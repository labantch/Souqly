using Souqly.Business.DTOs.Identity;
using Souqly.Domain.Enums;

namespace Souqly.Business.Interfaces.Services.Identity;

public interface IGovernorateService
{
    Task<IReadOnlyList<GovernorateDto>> GetActiveAsync(CancellationToken ct = default);
}

// Checkout (Cart & Orders) can use GetAsync / GetDefaultAsync; both are scoped to the owner.
public interface IAddressService
{
    Task<IReadOnlyList<AddressDto>> GetAllAsync(Guid userId, CancellationToken ct = default);
    Task<AddressDto?> GetAsync(Guid userId, int addressId, CancellationToken ct = default);
    Task<AddressDto?> GetDefaultAsync(Guid userId, CancellationToken ct = default);
    Task SaveAsync(Guid userId, AddressDto address, CancellationToken ct = default);
    Task SetDefaultAsync(Guid userId, int addressId, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, int addressId, CancellationToken ct = default);
}

public interface ISellerCoverageService
{
    /// <summary>Null when the seller has no storefront yet.</summary>
    Task<SellerCoverageDto?> GetForSellerAsync(Guid sellerUserId, CancellationToken ct = default);
    Task SaveAsync(Guid sellerUserId, IReadOnlyCollection<int> governorateIds, CancellationToken ct = default);
    Task<bool> IsGovernorateCoveredAsync(int storefrontId, int governorateId, CancellationToken ct = default);
}

public interface ISellerApplicationService
{
    Task<SellerApplicationDto?> GetLatestForUserAsync(Guid userId, CancellationToken ct = default);
    Task SubmitAsync(Guid userId, string businessName, string description, string phone, string nationalId, string location, string nationalIdFrontPath, string nationalIdBackPath, CancellationToken ct = default);
    Task<IReadOnlyList<SellerApplicationDto>> GetByStatusAsync(SellerApplicationStatus status, CancellationToken ct = default);
    Task DecideAsync(Guid adminId, int applicationId, bool approve, string? reason, CancellationToken ct = default);
}

public interface IAccountAdminService
{
    Task<UserPageDto> SearchAsync(string? query, string? role, int page, CancellationToken ct = default);
    Task SetSuspendedAsync(Guid adminId, Guid userId, bool suspended, string? reason, CancellationToken ct = default);
    Task<IReadOnlyList<HubOptionDto>> GetActiveHubsAsync(CancellationToken ct = default);
    Task CreateStaffAsync(Guid adminId, CreateStaffDto request, CancellationToken ct = default);
}
