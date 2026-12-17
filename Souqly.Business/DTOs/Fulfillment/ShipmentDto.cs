using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Fulfillment;

public class ShipmentDto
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
}

public class CreateShipmentDto
{
    public int SellerOrderId { get; set; }
    public int DeliveryProviderId { get; set; }
    public int AddressId { get; set; }
    public string TrackingNumber { get; set; } = null!;
    public string? Carrier { get; set; }
    public decimal DeliveryFee { get; set; }
    public string? DeliveryNotes { get; set; }
    public string? RecipientName { get; set; }
    public Guid CreatedByUserId { get; set; }
}

public class UpdateShipmentStatusDto
{
    public int ShipmentId { get; set; }
    public ShipmentStatus Status { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
    public Guid UpdatedByUserId { get; set; }
}

public class ShipmentStatusHistoryDto
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public ShipmentStatus Status { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}
