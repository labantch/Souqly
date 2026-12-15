namespace Souqly.Domain.Entities.Platform;

public class AIUsage
{
    public int Id { get; set; }
    public Guid? UserId { get; set; }
    public string Feature { get; set; } = null!;
    public int Count { get; set; }
    public DateOnly Date { get; set; }
}
