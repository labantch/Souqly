namespace Souqly.Business.DTOs.Hubs;

public sealed class HubHolidayDto
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
}
