namespace Souqly.Business.DTOs.Platform;

public sealed record AuditLogDto(long Id, Guid? ActorUserId, string Action, string EntityName, string EntityId, string? Details, DateTime At);
