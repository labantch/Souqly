using Souqly.DataAccess.Entities.Identity;

namespace Souqly.Domain.Entities.Hubs;

public class Hub
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int GovernorateId { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public int HandlingDays { get; set; } = 1;
    public string WorkingDays { get; set; } = "Saturday,Sunday,Monday,Tuesday,Wednesday,Thursday";
    public string ClosedDays { get; set; } = "Friday";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Governorate Governorate { get; set; } = null!;
    public ICollection<HubStaff> StaffMembers { get; set; } = new List<HubStaff>();
    public ICollection<HubTransit> Transits { get; set; } = new List<HubTransit>();
    public ICollection<HubReceipt> Receipts { get; set; } = new List<HubReceipt>();
    public ICollection<HubHoliday> Holidays { get; set; } = new List<HubHoliday>();
    public ICollection<HubGovernorateAssignment> GovernorateAssignments { get; set; } = new List<HubGovernorateAssignment>();
}
