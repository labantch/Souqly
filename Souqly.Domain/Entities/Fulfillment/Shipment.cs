using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Entities.Identity;

namespace Souqly.Domain.Entities.Fulfillment;

public class Shipment
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public int DeliveryProviderId { get; set; }
    public int AddressId { get; set; }
    public string TrackingNumber { get; set; } = null!;
    public string? Carrier { get; set; }
    public ShipmentStatus Status { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? EstimatedDeliveryAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public decimal DeliveryFee { get; set; }
    public string? DeliveryNotes { get; set; }
    public string? ProofPhotoUrl { get; set; }
    public string? RecipientSignatureUrl { get; set; }
    public string? RecipientName { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public SellerOrder SellerOrder { get; set; } = null!;
    public DeliveryProvider DeliveryProvider { get; set; } = null!;
    public Address Address { get; set; } = null!;
    public ICollection<ShipmentStatusHistory> StatusHistories { get; set; } = new List<ShipmentStatusHistory>();
    public ICollection<ReturnRequest> OriginalShipmentReturns { get; set; } = new List<ReturnRequest>();
    public ICollection<ReturnRequest> ReturnShipments { get; set; } = new List<ReturnRequest>();
}