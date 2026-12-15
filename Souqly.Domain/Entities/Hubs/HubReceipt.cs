using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Domain.Entities.Hubs;

public class HubReceipt
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int HubId { get; set; }
    public HubReceiptStatus Status { get; set; } = HubReceiptStatus.Expected;
    public Guid? ReceivedByUserId { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public int? ReceivedItemCount { get; set; }
    public bool? OuterPackageIntact { get; set; }
    public string? CheckResult { get; set; }
    public string? CheckReason { get; set; }
    public Guid? CheckedByUserId { get; set; }
    public DateTime? CheckedAt { get; set; }
    public DateTime? PackedAt { get; set; }
    public DateTime? ReadyForDispatchAt { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public HubExceptionDecision AdminDecision { get; set; } = HubExceptionDecision.None;
    public DateTime? ReplacementDeadline { get; set; }
    public Guid? DecidedByAdminId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public SellerOrder SellerOrder { get; set; } = null!;
    public Hub Hub { get; set; } = null!;
    public ICollection<HubReceiptPhoto> Photos { get; set; } = new List<HubReceiptPhoto>();
    public ICollection<HubReceiptStatusHistory> StatusHistory { get; set; } = new List<HubReceiptStatusHistory>();
}
