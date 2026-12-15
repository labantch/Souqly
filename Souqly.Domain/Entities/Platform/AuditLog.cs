namespace Souqly.Domain.Entities.Platform;

public class AuditLog
{
    public long Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = null!;
    public string EntityName { get; set; } = null!;
    public string EntityId { get; set; } = null!;
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}
