using Souqly.DataAccess.Entities.Identity;

namespace Souqly.Domain.Entities.Hubs;

// Transit times are configured per hub and governorate; hub-to-hub transfers are out of MVP scope.
public class HubTransit
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public int GovernorateId { get; set; }
    public int InboundDays { get; set; }
    public int OutboundDays { get; set; }
    public bool IsActive { get; set; } = true;
    public Hub Hub { get; set; } = null!;
    public Governorate Governorate { get; set; } = null!;
}
