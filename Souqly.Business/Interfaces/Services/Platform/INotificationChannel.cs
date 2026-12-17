namespace Souqly.Business.Interfaces.Services.Platform;

public sealed record NotificationMessage(Guid UserId, string Title, string Message, string TypeKey, string? ActionUrl);

// Optional providers implement this contract and are registered through DI. Name must be "Email" or "Sms" to match SystemSettings keys.
public interface INotificationChannel
{
    string Name { get; }
    Task<bool> IsEnabledAsync(CancellationToken cancellationToken = default);
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}
