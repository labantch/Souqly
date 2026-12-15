namespace Souqly.Domain.Entities.Hubs;

public class HubHoliday
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = null!;
    public Hub Hub { get; set; } = null!;
}
