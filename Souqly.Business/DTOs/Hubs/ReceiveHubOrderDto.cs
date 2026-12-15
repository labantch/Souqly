namespace Souqly.Business.DTOs.Hubs;

public sealed class ReceiveHubOrderDto
{
    public int SellerOrderId { get; set; }
    public int ReceivedItemCount { get; set; }
    public bool OuterPackageIntact { get; set; }
    public string? Notes { get; set; }
    public IReadOnlyCollection<string> PhotoPaths { get; set; } = Array.Empty<string>();
}
