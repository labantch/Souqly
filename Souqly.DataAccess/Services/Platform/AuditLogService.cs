using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Platform;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Platform;

namespace Souqly.DataAccess.Services.Platform;

public sealed class AuditLogService(SouqlyDbContext db) : IAuditLogService
{
    public Task AddAsync(Guid? actorUserId, string action, string entityName, string entityId, string? details = null, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(entityName) || string.IsNullOrWhiteSpace(entityId))
            throw new ArgumentException("Audit action, entity name and entity id are required.");
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action.Trim()[..Math.Min(action.Trim().Length, 80)],
            EntityName = entityName.Trim()[..Math.Min(entityName.Trim().Length, 80)],
            EntityId = entityId.Trim()[..Math.Min(entityId.Trim().Length, 50)],
            Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim()[..Math.Min(details.Trim().Length, 4000)],
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim()[..Math.Min(ipAddress.Trim().Length, 64)],
            At = DateTime.UtcNow
        });
        // The caller saves audit and the business change together in one EF transaction.
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetLatestAsync(int take = 100, CancellationToken cancellationToken = default) =>
        await db.AuditLogs.AsNoTracking().OrderByDescending(item => item.At)
            .Take(Math.Clamp(take, 1, 500))
            .Select(item => new AuditLogDto(item.Id, item.ActorUserId, item.Action, item.EntityName, item.EntityId, item.Details, item.At))
            .ToListAsync(cancellationToken);
}
