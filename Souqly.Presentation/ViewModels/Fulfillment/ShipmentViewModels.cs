using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.ViewModels.Fulfillment;

public class ShipmentViewModel
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public string TrackingNumber { get; set; } = null!;
    public string? Carrier { get; set; }
    public ShipmentStatus Status { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public decimal DeliveryFee { get; set; }
    public string? RecipientName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateShipmentViewModel
{
    [Range(1, int.MaxValue)]
    public int SellerOrderId { get; set; }

    [Range(1, int.MaxValue)]
    public int DeliveryProviderId { get; set; }

    [Range(1, int.MaxValue)]
    public int AddressId { get; set; }

    [Required]
    [StringLength(100)]
    public string TrackingNumber { get; set; } = null!;

    [StringLength(100)]
    public string? Carrier { get; set; }

    [Range(0, double.MaxValue)]
    public decimal DeliveryFee { get; set; }

    [StringLength(1000)]
    public string? DeliveryNotes { get; set; }

    [StringLength(200)]
    public string? RecipientName { get; set; }
}

public class UpdateShipmentStatusViewModel
{
    [Range(1, int.MaxValue)]
    public int ShipmentId { get; set; }

    [Required]
    public ShipmentStatus Status { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(1000)]
    public string? Note { get; set; }
}

public class ShipmentTrackingViewModel
{
    public int ShipmentId { get; set; }
    public string TrackingNumber { get; set; } = null!;
    public ShipmentStatus Status { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? EstimatedDeliveryAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public List<ShipmentStatusHistoryViewModel> Histories { get; set; } = new();
}

public class ShipmentStatusHistoryViewModel
{
    public ShipmentStatus Status { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}
