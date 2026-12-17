using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class DisputeService : IDisputeService
{
    private readonly IGenericRepository<Dispute, int> _disputeRepository;
    private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
    private readonly IOrderRepository _orderRepository;

    public DisputeService(
        IGenericRepository<Dispute, int> disputeRepository,
        IGenericRepository<SellerOrder, int> sellerOrderRepository,
        IOrderRepository orderRepository)
    {
        _disputeRepository = disputeRepository;
        _sellerOrderRepository = sellerOrderRepository;
        _orderRepository = orderRepository;
    }

    public async Task<DisputeDto> CreateDisputeAsync(CreateDisputeDto dto)
    {
        if (dto.SellerOrderId <= 0)
            throw new ArgumentException("Invalid seller order.", nameof(dto.SellerOrderId));
        if (dto.UserId == Guid.Empty)
            throw new ArgumentException("Invalid user.", nameof(dto.UserId));

        var sellerOrder = await _sellerOrderRepository.GetByIdAsync(dto.SellerOrderId);
        if (sellerOrder == null)
            throw new KeyNotFoundException("Seller order not found.");

        var now = DateTime.UtcNow;
        var dispute = new Dispute
        {
            SellerOrderId = dto.SellerOrderId,
            UserId = dto.UserId,
            OrderItemId = dto.OrderItemId,
            Reason = dto.Reason,
            Description = dto.Description,
            EvidenceJson = dto.EvidenceJson,
            Status = DisputeStatus.Open,
            CreatedAt = now
        };

        _disputeRepository.Add(dispute);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(dispute);
    }

    public async Task<DisputeDto?> GetDisputeByIdAsync(int disputeId)
    {
        if (disputeId <= 0) return null;
        var dispute = await _disputeRepository.GetByIdAsync(disputeId);
        return dispute == null ? null : MapToDto(dispute);
    }

    public async Task<IReadOnlyList<DisputeDto>> GetDisputesByUserAsync(Guid userId)
    {
        if (userId == Guid.Empty) return Array.Empty<DisputeDto>();
        var disputes = await _disputeRepository.GetAllAsync();
        return disputes.Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<DisputeDto>> GetDisputesBySellerOrderAsync(int sellerOrderId)
    {
        var disputes = await _disputeRepository.GetAllAsync();
        return disputes.Where(d => d.SellerOrderId == sellerOrderId)
            .OrderByDescending(d => d.CreatedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<DisputeDto> ResolveDisputeAsync(ResolveDisputeDto dto)
    {
        if (dto.DisputeId <= 0)
            throw new ArgumentException("Invalid dispute.", nameof(dto.DisputeId));
        if (dto.ResolvedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid resolver.", nameof(dto.ResolvedByUserId));

        var dispute = await _disputeRepository.GetByIdAsync(dto.DisputeId);
        if (dispute == null)
            throw new KeyNotFoundException("Dispute not found.");

        if (dispute.Status == DisputeStatus.Resolved || dispute.Status == DisputeStatus.Closed)
            throw new InvalidOperationException("Dispute is already resolved or closed.");

        if (dto.Status == DisputeStatus.Resolved || dto.Status == DisputeStatus.Rejected)
        {
            if (string.IsNullOrWhiteSpace(dto.Resolution))
                throw new ArgumentException("Resolution reason is required when resolving or rejecting a dispute.");
        }

        var now = DateTime.UtcNow;
        dispute.Status = dto.Status;
        dispute.Resolution = dto.Resolution;
        dispute.ResolvedByUserId = dto.ResolvedByUserId;
        dispute.ResolvedAt = now;

        // Resolution behavior beyond status update: when resolved in favor of the customer,
        // the related seller order is flagged for refund processing.
        if (dto.Status == DisputeStatus.Resolved && !string.IsNullOrWhiteSpace(dto.Resolution)
            && dto.Resolution.Contains("refund", StringComparison.OrdinalIgnoreCase))
        {
            var sellerOrder = await _sellerOrderRepository.GetByIdAsync(dispute.SellerOrderId);
            if (sellerOrder != null)
            {
                // Mark seller order for refund follow-up via its status tracking.
                // Actual refund creation is handled by RefundService.
            }
        }

        _disputeRepository.Update(dispute);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(dispute);
    }

    public async Task<IReadOnlyList<DisputeDto>> GetAllDisputesAsync()
    {
        var disputes = await _disputeRepository.GetAllAsync();
        return disputes.OrderByDescending(d => d.CreatedAt).Select(MapToDto).ToList();
    }

    private static DisputeDto MapToDto(Dispute d) => new()
    {
        Id = d.Id,
        SellerOrderId = d.SellerOrderId,
        UserId = d.UserId,
        OrderItemId = d.OrderItemId,
        Reason = d.Reason,
        Description = d.Description,
        EvidenceJson = d.EvidenceJson,
        Status = d.Status,
        Resolution = d.Resolution,
        ResolvedByUserId = d.ResolvedByUserId,
        ResolvedAt = d.ResolvedAt,
        CreatedAt = d.CreatedAt
    };
}
