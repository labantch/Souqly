using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class RefundService : IRefundService
{
    private readonly IGenericRepository<Refund, int> _refundRepository;
    private readonly IGenericRepository<Payment, int> _paymentRepository;
    private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IOrderRepository _orderRepository;

    public RefundService(
        IGenericRepository<Refund, int> refundRepository,
        IGenericRepository<Payment, int> paymentRepository,
        IGenericRepository<SellerOrder, int> sellerOrderRepository,
        IPaymentGateway paymentGateway,
        IOrderRepository orderRepository)
    {
        _refundRepository = refundRepository;
        _paymentRepository = paymentRepository;
        _sellerOrderRepository = sellerOrderRepository;
        _paymentGateway = paymentGateway;
        _orderRepository = orderRepository;
    }

    public async Task<RefundDto> CreateRefundAsync(CreateRefundDto dto)
    {
        if (dto.PaymentId <= 0)
            throw new ArgumentException("Invalid payment.", nameof(dto.PaymentId));
        if (dto.SellerOrderId <= 0)
            throw new ArgumentException("Invalid seller order.", nameof(dto.SellerOrderId));
        if (dto.Amount <= 0)
            throw new ArgumentException("Refund amount must be greater than zero.", nameof(dto.Amount));
        if (dto.RequestedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid user.", nameof(dto.RequestedByUserId));

        var payment = await _paymentRepository.GetByIdAsync(dto.PaymentId);
        if (payment == null)
            throw new KeyNotFoundException("Payment not found.");

        var sellerOrder = await _sellerOrderRepository.GetByIdAsync(dto.SellerOrderId);
        if (sellerOrder == null)
            throw new KeyNotFoundException("Seller order not found.");

        var refundable = await GetRefundableAmountAsync(dto.PaymentId);
        if (dto.Amount > refundable)
            throw new InvalidOperationException("Refund amount exceeds the remaining refundable amount.");

        // Prevent duplicate requested refunds for the same payment.
        var existingRefunds = await _refundRepository.GetAllAsync();
        if (existingRefunds.Any(r => r.PaymentId == dto.PaymentId && r.Status == RefundStatus.Requested))
            throw new InvalidOperationException("A refund request is already pending for this payment.");

        var now = DateTime.UtcNow;
        var refund = new Refund
        {
            PaymentId = dto.PaymentId,
            SellerOrderId = dto.SellerOrderId,
            Amount = dto.Amount,
            Reason = dto.Reason,
            Status = RefundStatus.Requested,
            RequestedByUserId = dto.RequestedByUserId,
            CreatedAt = now
        };

        _refundRepository.Add(refund);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(refund);
    }

    public async Task<RefundDto?> GetRefundByIdAsync(int refundId)
    {
        if (refundId <= 0) return null;
        var refund = await _refundRepository.GetByIdAsync(refundId);
        return refund == null ? null : MapToDto(refund);
    }

    public async Task<IReadOnlyList<RefundDto>> GetRefundsByPaymentAsync(int paymentId)
    {
        var refunds = await _refundRepository.GetAllAsync();
        return refunds.Where(r => r.PaymentId == paymentId).Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<RefundDto>> GetRefundsBySellerOrderAsync(int sellerOrderId)
    {
        var refunds = await _refundRepository.GetAllAsync();
        return refunds.Where(r => r.SellerOrderId == sellerOrderId).Select(MapToDto).ToList();
    }

    public async Task<RefundDto> ReviewRefundAsync(ReviewRefundDto dto)
    {
        if (dto.RefundId <= 0)
            throw new ArgumentException("Invalid refund.", nameof(dto.RefundId));
        if (dto.ReviewedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid reviewer.", nameof(dto.ReviewedByUserId));

        var refund = await _refundRepository.GetByIdAsync(dto.RefundId);
        if (refund == null)
            throw new KeyNotFoundException("Refund not found.");

        if (refund.Status != RefundStatus.Requested)
            throw new InvalidOperationException("Only requested refunds can be reviewed.");

        var now = DateTime.UtcNow;
        refund.Status = dto.Status;
        refund.ReviewedByUserId = dto.ReviewedByUserId;
        refund.ReviewedAt = now;
        refund.AdminNote = dto.AdminNote;

        // RefundedAt is set only when the refund is actually completed, not when approved.
        if (dto.Status == RefundStatus.Approved)
        {
            refund.RefundedAt = null;
        }

        _refundRepository.Update(refund);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(refund);
    }

    public async Task<RefundDto> ProcessRefundAsync(ProcessRefundDto dto)
    {
        if (dto.RefundId <= 0)
            throw new ArgumentException("Invalid refund.", nameof(dto.RefundId));

        var refund = await _refundRepository.GetByIdAsync(dto.RefundId);
        if (refund == null)
            throw new KeyNotFoundException("Refund not found.");

        if (refund.Status == RefundStatus.Completed || refund.Status == RefundStatus.Failed)
            throw new InvalidOperationException("Refund is already completed or failed.");

        if (refund.Status != RefundStatus.Approved)
            throw new InvalidOperationException("Only approved refunds can be processed.");

        var now = DateTime.UtcNow;

        if (dto.Success)
        {
            // Execute the refund through the gateway before marking as completed.
            var gatewaySucceeded = await _paymentGateway.RefundAsync(
                string.Empty, refund.Amount, refund.Reason);

            if (!gatewaySucceeded)
            {
                refund.Status = RefundStatus.Failed;
                refund.GatewayRefundId = null;
                refund.RefundedAt = null;
                _refundRepository.Update(refund);
                await _orderRepository.SaveChangesAsync();
                return MapToDto(refund);
            }

            refund.Status = RefundStatus.Completed;
            refund.GatewayRefundId = dto.GatewayRefundId;
            refund.RefundedAt = now;

            var payment = await _paymentRepository.GetByIdAsync(refund.PaymentId);
            if (payment != null)
            {
                payment.RefundedAmount += refund.Amount;
                if (payment.RefundedAmount >= payment.Amount)
                    payment.Status = PaymentStatus.Refunded;
                else
                    payment.Status = PaymentStatus.PartiallyRefunded;
                payment.UpdatedAt = now;
                _paymentRepository.Update(payment);
            }
        }
        else
        {
            refund.Status = RefundStatus.Failed;
            refund.GatewayRefundId = dto.GatewayRefundId;
            refund.RefundedAt = null;
        }

        _refundRepository.Update(refund);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(refund);
    }

    public async Task<IReadOnlyList<RefundDto>> GetAllRefundsAsync()
    {
        var refunds = await _refundRepository.GetAllAsync();
        return refunds.Select(MapToDto).ToList();
    }

    public async Task<decimal> GetRefundableAmountAsync(int paymentId)
    {
        var payment = await _paymentRepository.GetByIdAsync(paymentId);
        if (payment == null) return 0;
        return payment.Amount - payment.RefundedAmount;
    }

    private static RefundDto MapToDto(Refund r) => new()
    {
        Id = r.Id,
        PaymentId = r.PaymentId,
        SellerOrderId = r.SellerOrderId,
        Amount = r.Amount,
        Reason = r.Reason,
        Status = r.Status,
        RequestedByUserId = r.RequestedByUserId,
        ReviewedByUserId = r.ReviewedByUserId,
        ReviewedAt = r.ReviewedAt,
        AdminNote = r.AdminNote,
        RefundedAt = r.RefundedAt,
        GatewayRefundId = r.GatewayRefundId,
        CreatedAt = r.CreatedAt
    };
}
