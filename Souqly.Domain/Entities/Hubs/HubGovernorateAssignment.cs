using Souqly.DataAccess.Entities.Identity;

namespace Souqly.Domain.Entities.Hubs;

public class HubGovernorateAssignment
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public int GovernorateId { get; set; }
    public Hub Hub { get; set; } = null!;
    public Governorate Governorate { get; set; } = null!;
}
