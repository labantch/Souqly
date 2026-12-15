namespace Souqly.Domain.Entities.Platform;

public class Notification
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string TypeKey { get; set; } = "Info";
    public string Channel { get; set; } = "InApp";
    public string? ActionUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
