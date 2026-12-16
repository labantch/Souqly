using Souqly.Business.DTOs.Hubs;

namespace Souqly.Business.Interfaces.Services.Hubs;

public interface IHubAdminService
{
    Task<IReadOnlyList<HubExceptionDto>> GetOpenExceptionsAsync(CancellationToken cancellationToken = default);
    Task<HubPhotoDto?> GetPhotoAsync(int photoId, CancellationToken cancellationToken = default);
    Task ResolveExceptionAsync(Guid adminUserId, ResolveHubExceptionDto request, CancellationToken cancellationToken = default);
    Task ProcessExpiredReplacementsAsync(CancellationToken cancellationToken = default);
    Task ProcessLateSellerOrdersAsync(CancellationToken cancellationToken = default);
}
