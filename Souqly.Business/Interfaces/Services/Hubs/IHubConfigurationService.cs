using Souqly.Business.DTOs.Hubs;

namespace Souqly.Business.Interfaces.Services.Hubs;

public interface IHubConfigurationService
{
    Task<IReadOnlyList<HubConfigurationDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<int?> GetActiveHubIdForGovernorateAsync(int governorateId, CancellationToken cancellationToken = default);
    Task<HubTransitDto?> GetTransitAsync(int hubId, int governorateId, CancellationToken cancellationToken = default);
    Task<IReadOnlySet<DateOnly>> GetHolidaysAsync(int hubId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task<int> SaveAsync(Guid adminUserId, HubConfigurationDto request, CancellationToken cancellationToken = default);
    Task SaveTransitAsync(Guid adminUserId, HubTransitDto request, CancellationToken cancellationToken = default);
    Task AssignGovernorateAsync(Guid adminUserId, HubGovernorateAssignmentDto request, CancellationToken cancellationToken = default);
    Task AddHolidayAsync(Guid adminUserId, HubHolidayDto request, CancellationToken cancellationToken = default);
    Task AssignStaffAsync(Guid adminUserId, HubStaffAssignmentDto request, CancellationToken cancellationToken = default);
}
