using Souqly.Business.DTOs.Platform;

namespace Souqly.Business.Interfaces.Services;

public interface IPlatformAdminService
{
    Task<IReadOnlyList<SystemSettingDto>> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task SaveSettingAsync(Guid adminUserId, SystemSettingDto setting, CancellationToken cancellationToken = default);
}
