namespace Souqly.DataAccess.Hubs;

public sealed class HubScope
{
    public int? HubId { get; set; }
    public bool IsHubStaff { get; set; }
    public bool BypassHubFilter { get; set; }
}
