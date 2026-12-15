namespace Souqly.Domain.Entities.Hubs;

public class HubReceiptPhoto
{
    public int Id { get; set; }
    public int HubReceiptId { get; set; }
    public string Path { get; set; } = null!;
    // Check = receiving/QC evidence; Pack = packed parcel evidence.
    public string Purpose { get; set; } = "Check";
    public string? Caption { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public HubReceipt HubReceipt { get; set; } = null!;
}
