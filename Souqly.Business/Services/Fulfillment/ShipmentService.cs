using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class ShipmentService : IShipmentService
{
    private readonly IGenericRepository<Shipment, int> _shipmentRepository;
    private readonly IGenericRepository<ShipmentStatusHistory, int> _historyRepository;
    private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
    private readonly IOrderRepository _orderRepository;

    public ShipmentService(
        IGenericRepository<Shipment, int> shipmentRepository,
        IGenericRepository<ShipmentStatusHistory, int> historyRepository,
        IGenericRepository<SellerOrder, int> sellerOrderRepository,
        IOrderRepository orderRepository)
    {
        _shipmentRepository = shipmentRepository;
        _historyRepository = historyRepository;
        _sellerOrderRepository = sellerOrderRepository;
        _orderRepository = orderRepository;
    }

    public async Task<ShipmentDto> CreateShipmentAsync(CreateShipmentDto dto)
    {
        if (dto.SellerOrderId <= 0)
            throw new ArgumentException("Invalid seller order.", nameof(dto.SellerOrderId));
        if (dto.DeliveryProviderId <= 0)
            throw new ArgumentException("Invalid delivery provider.", nameof(dto.DeliveryProviderId));
        if (dto.AddressId <= 0)
            throw new ArgumentException("Invalid address.", nameof(dto.AddressId));
        if (string.IsNullOrWhiteSpace(dto.TrackingNumber))
            throw new ArgumentException("Tracking number is required.", nameof(dto.TrackingNumber));

        var sellerOrder = await _sellerOrderRepository.GetByIdAsync(dto.SellerOrderId);
        if (sellerOrder == null)
            throw new KeyNotFoundException("Seller order not found.");

        var existing = await _shipmentRepository.GetAllAsync();
        if (existing.Any(s => s.TrackingNumber == dto.TrackingNumber))
            throw new InvalidOperationException("Tracking number already exists.");

        var now = DateTime.UtcNow;
        var shipment = new Shipment
        {
            SellerOrderId = dto.SellerOrderId,
            DeliveryProviderId = dto.DeliveryProviderId,
            AddressId = dto.AddressId,
            TrackingNumber = dto.TrackingNumber,
            Carrier = dto.Carrier,
            Status = ShipmentStatus.Pending,
            DeliveryFee = dto.DeliveryFee,
            DeliveryNotes = dto.DeliveryNotes,
            RecipientName = dto.RecipientName,
            CreatedAt = now
        };

        _shipmentRepository.Add(shipment);
        await _orderRepository.SaveChangesAsync();

        // Record initial status history
        _historyRepository.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            Status = ShipmentStatus.Pending,
            Location = null,
            Note = "Shipment created",
            UpdatedByUserId = dto.CreatedByUserId,
            CreatedAt = now
        });
        await _orderRepository.SaveChangesAsync();

        return MapToDto(shipment);
    }

    public async Task<ShipmentDto?> GetShipmentByIdAsync(int shipmentId)
    {
        if (shipmentId <= 0) return null;
        var shipment = await _shipmentRepository.GetByIdAsync(shipmentId);
        return shipment == null ? null : MapToDto(shipment);
    }

    public async Task<ShipmentDto?> GetShipmentBySellerOrderAsync(int sellerOrderId)
    {
        if (sellerOrderId <= 0) return null;
        var shipments = await _shipmentRepository.GetAllAsync();
        var shipment = shipments.FirstOrDefault(s => s.SellerOrderId == sellerOrderId);
        return shipment == null ? null : MapToDto(shipment);
    }

    public async Task UpdateShipmentStatusAsync(UpdateShipmentStatusDto dto)
    {
        if (dto.ShipmentId <= 0)
            throw new ArgumentException("Invalid shipment.", nameof(dto.ShipmentId));

        if (dto.UpdatedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid user.", nameof(dto.UpdatedByUserId));

        var shipment = await _shipmentRepository.GetByIdAsync(dto.ShipmentId);
        if (shipment == null)
            throw new KeyNotFoundException("Shipment not found.");

        if (!IsValidTransition(shipment.Status, dto.Status))
            throw new InvalidOperationException($"Invalid shipment status transition from {shipment.Status} to {dto.Status}.");

        var now = DateTime.UtcNow;
        await _orderRepository.ExecuteInTransactionAsync(async () =>
        {
            shipment.Status = dto.Status;
            shipment.UpdatedAt = now;

            switch (dto.Status)
            {
                case ShipmentStatus.PickedUp:
                    shipment.ShippedAt = now;
                    break;
                case ShipmentStatus.Delivered:
                    shipment.DeliveredAt = now;
                    break;
            }

            _shipmentRepository.Update(shipment);

            _historyRepository.Add(new ShipmentStatusHistory
            {
                ShipmentId = shipment.Id,
                Status = dto.Status,
                Location = dto.Location,
                Note = dto.Note,
                UpdatedByUserId = dto.UpdatedByUserId,
                CreatedAt = now
            });

            await _orderRepository.SaveChangesAsync();
        });
    }

    public async Task<IReadOnlyList<ShipmentStatusHistoryDto>> GetShipmentStatusHistoryAsync(int shipmentId)
    {
        if (shipmentId <= 0) return Array.Empty<ShipmentStatusHistoryDto>();
        var histories = await _historyRepository.GetAllAsync();
        return histories.Where(h => h.ShipmentId == shipmentId)
            .OrderBy(h => h.CreatedAt)
            .Select(h => new ShipmentStatusHistoryDto
            {
                Id = h.Id,
                ShipmentId = h.ShipmentId,
                Status = h.Status,
                Location = h.Location,
                Note = h.Note,
                CreatedAt = h.CreatedAt
            }).ToList();
    }

    public async Task<IReadOnlyList<ShipmentDto>> GetAllShipmentsAsync()
    {
        var shipments = await _shipmentRepository.GetAllAsync();
        return shipments.Select(MapToDto).ToList();
    }

    private static bool IsValidTransition(ShipmentStatus from, ShipmentStatus to)
    {
        if (from == to) return true;

        return (from, to) switch
        {
            (ShipmentStatus.Pending, ShipmentStatus.Assigned) => true,
            (ShipmentStatus.Pending, ShipmentStatus.PickedUp) => true,
            (ShipmentStatus.Pending, ShipmentStatus.Delivered) => true,
            (ShipmentStatus.Pending, ShipmentStatus.Failed) => true,
            (ShipmentStatus.Pending, ShipmentStatus.Returned) => true,
            (ShipmentStatus.Assigned, ShipmentStatus.PickedUp) => true,
            (ShipmentStatus.Assigned, ShipmentStatus.Failed) => true,
            (ShipmentStatus.PickedUp, ShipmentStatus.InTransit) => true,
            (ShipmentStatus.PickedUp, ShipmentStatus.Delivered) => true,
            (ShipmentStatus.PickedUp, ShipmentStatus.Failed) => true,
            (ShipmentStatus.PickedUp, ShipmentStatus.Returned) => true,
            (ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery) => true,
            (ShipmentStatus.InTransit, ShipmentStatus.Delivered) => true,
            (ShipmentStatus.InTransit, ShipmentStatus.Failed) => true,
            (ShipmentStatus.InTransit, ShipmentStatus.Returned) => true,
            (ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered) => true,
            (ShipmentStatus.OutForDelivery, ShipmentStatus.Failed) => true,
            (ShipmentStatus.OutForDelivery, ShipmentStatus.Returned) => true,
            (ShipmentStatus.Failed, ShipmentStatus.Pending) => true,
            (ShipmentStatus.Delivered, ShipmentStatus.Returned) => true,
            _ => false
        };
    }

    private static ShipmentDto MapToDto(Shipment s) => new()
    {
        Id = s.Id,
        SellerOrderId = s.SellerOrderId,
        DeliveryProviderId = s.DeliveryProviderId,
        AddressId = s.AddressId,
        TrackingNumber = s.TrackingNumber,
        Carrier = s.Carrier,
        Status = s.Status,
        ShippedAt = s.ShippedAt,
        EstimatedDeliveryAt = s.EstimatedDeliveryAt,
        DeliveredAt = s.DeliveredAt,
        DeliveryFee = s.DeliveryFee,
        DeliveryNotes = s.DeliveryNotes,
        ProofPhotoUrl = s.ProofPhotoUrl,
        RecipientSignatureUrl = s.RecipientSignatureUrl,
        RecipientName = s.RecipientName,
        FailureReason = s.FailureReason,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
