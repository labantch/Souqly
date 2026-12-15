using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Hubs;

public sealed class ResolveHubExceptionDto
{
    public int ReceiptId { get; set; }
    public HubExceptionDecision Decision { get; set; }
    public string ResolutionNotes { get; set; } = string.Empty;
}
