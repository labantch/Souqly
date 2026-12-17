using Souqly.Business.DTOs.Platform;

namespace Souqly.Business.Interfaces.Services.Platform;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid userId, long notificationId, CancellationToken cancellationToken = default);
    Task CreateAsync(Guid userId, string title, string message, string typeKey = "Info", string? actionUrl = null, CancellationToken cancellationToken = default);
}
