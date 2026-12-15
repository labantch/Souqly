namespace Souqly.Business.DTOs.Hubs;

public sealed class HubConfigurationDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int GovernorateId { get; set; }
    public string GovernorateName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public int HandlingDays { get; set; } = 1;
    public string WorkingDays { get; set; } = "Saturday,Sunday,Monday,Tuesday,Wednesday,Thursday";
    public string ClosedDays { get; set; } = "Friday";
    public bool IsActive { get; set; } = true;
}
