using Souqly.Domain.Enums;

namespace Souqly.Domain.Entities.Hubs;

public class HubReceiptStatusHistory
{
    public int Id { get; set; }
    public int HubReceiptId { get; set; }
    public HubReceiptStatus? FromStatus { get; set; }
    public HubReceiptStatus ToStatus { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
    public HubReceipt HubReceipt { get; set; } = null!;
}
