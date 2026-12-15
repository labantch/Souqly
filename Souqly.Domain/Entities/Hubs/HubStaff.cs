namespace Souqly.Domain.Entities.Hubs;

// UserId is the primary key: one Hub Staff account can belong to exactly one hub.
public class HubStaff
{
    public Guid UserId { get; set; }
    public int HubId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public Hub Hub { get; set; } = null!;
}
