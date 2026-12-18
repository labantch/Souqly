using Souqly.Domain.Enums;

namespace Souqly.Domain.Entities.Fulfillment;

public class ReturnPhoto
{
    public int Id { get; set; }
    public int ReturnRequestId { get; set; }
    public string Url { get; set; } = null!;
    public ReturnPhotoStage Stage { get; set; }
    public string? Caption { get; set; }
    public DateTime CreatedAt { get; set; }

    public ReturnRequest ReturnRequest { get; set; } = null!;
}