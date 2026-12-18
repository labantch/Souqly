using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Platform;
using Souqly.Business.Interfaces.Services;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Platform;

namespace Souqly.DataAccess.Services;

public sealed class PlatformAdminService(SouqlyDbContext db, IAuditLogService audit) : IPlatformAdminService
{
    public async Task<IReadOnlyList<SystemSettingDto>> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        await db.SystemSettings.AsNoTracking().OrderBy(setting => setting.Key)
            .Select(setting => new SystemSettingDto { Key = setting.Key, Value = setting.Value, Description = setting.Description })
            .ToListAsync(cancellationToken);

    public async Task SaveSettingAsync(Guid adminUserId, SystemSettingDto setting, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        if (string.IsNullOrWhiteSpace(setting.Key)) throw new ArgumentException("Setting key is required.");
        if (setting.Key.Trim().Length > 100 || (setting.Value?.Length ?? 0) > 500)
            throw new ArgumentException("Setting key/value exceeds the allowed length.");

        var key = setting.Key.Trim();
        var value = setting.Value ?? string.Empty;
        ValidateSetting(key, value);
        var item = await db.SystemSettings.SingleOrDefaultAsync(existing => existing.Key == key, cancellationToken);
        if (item is null)
        {
            item = new SystemSetting { Key = key };
            db.SystemSettings.Add(item);
        }
        item.Value = value;
        item.Description = string.IsNullOrWhiteSpace(setting.Description) ? null : setting.Description.Trim()[..Math.Min(setting.Description.Trim().Length, 500)];
        item.UpdatedAt = DateTime.UtcNow;
        item.UpdatedByUserId = adminUserId;
        await audit.AddAsync(adminUserId, "SystemSettingUpdated", "SystemSetting", key,
            "System setting value updated.", cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateSetting(string key, string value)
    {
        if (key is "Hub.HandlingDays.Default" or "Hub.ReplacementWaitDays" or "Hub.LateGraceDays")
        {
            if (!int.TryParse(value, out var days) || days < (key == "Hub.HandlingDays.Default" ? 0 : 1))
                throw new ArgumentException($"{key} must be a valid non-negative/positive number of days.");
        }

        if (key is "Notification.InAppEnabled" or "Notification.EmailEnabled" or "Notification.SmsEnabled")
        {
            if (!bool.TryParse(value, out var enabled))
                throw new ArgumentException($"{key} must be true or false.");
            if (key == "Notification.InAppEnabled" && !enabled)
                throw new ArgumentException("In-app notifications are required and cannot be disabled.");
        }

        if (key == "Hub.ClosedDays.Default")
        {
            var validDays = new HashSet<string>(["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"], StringComparer.OrdinalIgnoreCase);
            var days = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (days.Any(day => !validDays.Contains(day)))
                throw new ArgumentException("Hub.ClosedDays.Default contains an invalid day name.");
        }

        if (key is "Checkout.DeliveryFeePerSeller" or "Checkout.CommissionRate" or "Checkout.CodDepositRate")
        {
            if (!decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number) || number < 0)
                throw new ArgumentException($"{key} must be a non-negative number (use a dot for decimals).");

            if (key is "Checkout.CommissionRate" or "Checkout.CodDepositRate" && number > 1)
                throw new ArgumentException($"{key} must be between 0 and 1 (0.10 = 10%).");
        }
    }
}