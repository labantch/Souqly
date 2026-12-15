namespace Souqly.Business.DTOs.Hubs;

public sealed class HubTransitDto
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public int GovernorateId { get; set; }
    public string GovernorateName { get; set; } = string.Empty;
    public int InboundDays { get; set; }
    public int OutboundDays { get; set; }
    public bool IsActive { get; set; } = true;
}
