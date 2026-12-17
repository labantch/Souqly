using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Souqly.Business.DTOs.Platform;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Platform;

namespace Souqly.DataAccess.Services.Platform;

public sealed class NotificationService(
    SouqlyDbContext db,
    IEnumerable<INotificationChannel> channels,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.Notifications.AsNoTracking().Where(item => item.UserId == userId && item.Channel == "InApp")
            .OrderByDescending(item => item.CreatedAt).Take(50)
            .Select(item => new NotificationDto(item.Id, item.Title, item.Message, item.TypeKey, item.Channel, item.ActionUrl, item.IsRead, item.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task MarkAsReadAsync(Guid userId, long notificationId, CancellationToken cancellationToken = default)
    {
        var item = await db.Notifications.SingleOrDefaultAsync(
            notification => notification.Id == notificationId && notification.UserId == userId && notification.Channel == "InApp", cancellationToken)
            ?? throw new KeyNotFoundException("Notification not found.");
        if (item.IsRead) return;
        item.IsRead = true;
        item.ReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CreateAsync(Guid userId, string title, string message, string typeKey = "Info", string? actionUrl = null, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A valid notification recipient is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Notification title and message are required.");

        var notification = new Notification
        {
            UserId = userId, Title = title.Trim()[..Math.Min(title.Trim().Length, 160)],
            Message = message.Trim()[..Math.Min(message.Trim().Length, 2000)],
            TypeKey = string.IsNullOrWhiteSpace(typeKey) ? "Info" : typeKey.Trim()[..Math.Min(typeKey.Trim().Length, 80)],
            Channel = "InApp",
            ActionUrl = string.IsNullOrWhiteSpace(actionUrl) ? null : actionUrl.Trim()[..Math.Min(actionUrl.Trim().Length, 500)],
            CreatedAt = DateTime.UtcNow
        };
        try
        {
            db.Notifications.Add(notification);
            await db.SaveChangesAsync(cancellationToken); // In-app notification is the required channel.
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "In-app notification persistence failed for user {UserId}; the primary operation remains committed.", userId);
            db.Entry(notification).State = EntityState.Detached;
            return;
        }

        var messageModel = new NotificationMessage(userId, notification.Title, notification.Message, notification.TypeKey, notification.ActionUrl);
        foreach (var channel in channels)
        {
            Notification? channelRecord = null;
            try
            {
                var settingKey = $"Notification.{channel.Name}Enabled";
                var settingValue = await db.SystemSettings.AsNoTracking()
                    .Where(setting => setting.Key == settingKey)
                    .Select(setting => setting.Value)
                    .SingleOrDefaultAsync(cancellationToken);
                if (bool.TryParse(settingValue, out var enabled) && enabled &&
                    await channel.IsEnabledAsync(cancellationToken))
                {
                    await channel.SendAsync(messageModel, cancellationToken);
                    channelRecord = new Notification
                    {
                        UserId = userId, Title = notification.Title, Message = notification.Message,
                        TypeKey = notification.TypeKey, Channel = channel.Name, ActionUrl = notification.ActionUrl,
                        IsRead = true, CreatedAt = DateTime.UtcNow
                    };
                    db.Notifications.Add(channelRecord);
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
            catch (Exception exception)
            {
                if (channelRecord is not null) db.Entry(channelRecord).State = EntityState.Detached;
                // Optional Email/SMS failures must never undo the saved in-app notification.
                logger.LogWarning(exception, "Optional notification channel {ChannelName} failed.", channel.Name);
            }
        }
    }
}
