using Souqly.Domain.Enums;

namespace Souqly.Domain.Entities.Fulfillment;

public class ShipmentStatusHistory
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public ShipmentStatus Status { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
    public Guid UpdatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Shipment Shipment { get; set; } = null!;
}