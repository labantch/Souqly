namespace Souqly.Business.DTOs.Hubs;

public sealed class QualityCheckHubOrderDto
{
    public bool Passed { get; set; }
    public string? Notes { get; set; }
    public IReadOnlyCollection<string> PhotoPaths { get; set; } = Array.Empty<string>();
}
