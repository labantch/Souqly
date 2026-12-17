using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Domain.Entities.Fulfillment;

public class ReturnRequest
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int OrderItemId { get; set; }
    public Guid UserId { get; set; }
    public int ShipmentId { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
    public string? ImagesJson { get; set; }
    public ReturnRequestStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? RejectionReason { get; set; }
    public int? ReturnShipmentId { get; set; }
    public decimal RefundAmount { get; set; }
    public DateTime? CompletedAt { get; set; }

    public SellerOrder SellerOrder { get; set; } = null!;
    public OrderItem OrderItem { get; set; } = null!;
    public Shipment Shipment { get; set; } = null!;
    public Shipment? ReturnShipment { get; set; }
    public ICollection<ReturnPhoto> Photos { get; set; } = new List<ReturnPhoto>();
}