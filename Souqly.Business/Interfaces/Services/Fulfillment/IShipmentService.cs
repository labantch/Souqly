using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IShipmentService
{
    Task<ShipmentDto> CreateShipmentAsync(CreateShipmentDto dto);
    Task<ShipmentDto?> GetShipmentByIdAsync(int shipmentId);
    Task<ShipmentDto?> GetShipmentBySellerOrderAsync(int sellerOrderId);
    Task UpdateShipmentStatusAsync(UpdateShipmentStatusDto dto);
    Task<IReadOnlyList<ShipmentStatusHistoryDto>> GetShipmentStatusHistoryAsync(int shipmentId);
    Task<IReadOnlyList<ShipmentDto>> GetAllShipmentsAsync();
}
