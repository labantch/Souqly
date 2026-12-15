namespace Souqly.Business.DTOs.Hubs;

public sealed class PackHubOrderDto
{
    public IReadOnlyCollection<string> PhotoPaths { get; set; } = Array.Empty<string>();
}
