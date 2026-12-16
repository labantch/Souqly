using Souqly.Business.DTOs.Platform;

namespace Souqly.Business.Interfaces.Services.Platform;

public interface IAuditLogService
{
    Task AddAsync(Guid? actorUserId, string action, string entityName, string entityId, string? details = null, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLogDto>> GetLatestAsync(int take = 100, CancellationToken cancellationToken = default);
}
