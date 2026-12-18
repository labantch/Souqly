using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Presentation.ViewModels.Orders;

public sealed class CustomerShipmentViewModel
{
    public ShipmentDto Shipment { get; set; } = new();
    public string OrderReference { get; set; } = string.Empty;
    public string SellerOrderReference { get; set; } = string.Empty;
    public string? StorefrontName { get; set; }
    public int ParentOrderId { get; set; }
    public IReadOnlyList<ShipmentStatusHistoryDto> History { get; set; } = Array.Empty<ShipmentStatusHistoryDto>();
}
