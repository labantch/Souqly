namespace Souqly.Business.DTOs.Platform;

public sealed record NotificationDto(long Id, string Title, string Message, string TypeKey, string Channel, string? ActionUrl, bool IsRead, DateTime CreatedAt);
