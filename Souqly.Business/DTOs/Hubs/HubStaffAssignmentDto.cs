namespace Souqly.Business.DTOs.Hubs;

public sealed class HubStaffAssignmentDto
{
    public Guid UserId { get; set; }
    public int HubId { get; set; }
    public bool IsActive { get; set; } = true;
}
