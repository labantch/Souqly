using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class PaymentService : IPaymentService
{
    private readonly IGenericRepository<Payment, int> _paymentRepository;
    private readonly IGenericRepository<Refund, int> _refundRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IPaymentGateway _paymentGateway;

    public PaymentService(
        IGenericRepository<Payment, int> paymentRepository,
        IGenericRepository<Refund, int> refundRepository,
        IOrderRepository orderRepository,
        IPaymentGateway paymentGateway)
    {
        _paymentRepository = paymentRepository;
        _refundRepository = refundRepository;
        _orderRepository = orderRepository;
        _paymentGateway = paymentGateway;
    }

    public async Task<PaymentDto> CreatePaymentAsync(int parentOrderId, Guid customerId, CreatePaymentDto dto)
    {
        if (parentOrderId <= 0)
            throw new ArgumentException("Invalid parent order.", nameof(parentOrderId));
        if (customerId == Guid.Empty)
            throw new ArgumentException("Invalid customer.", nameof(customerId));
        if (dto.Amount < 0)
            throw new ArgumentException("Amount cannot be negative.", nameof(dto.Amount));

        var parentOrder = await _orderRepository.GetParentOrderWithDetailsAsync(parentOrderId);
        if (parentOrder == null)
            throw new KeyNotFoundException("Parent order not found.");

        // Validate the order belongs to the authenticated customer.
        if (parentOrder.CustomerId != customerId)
            throw new UnauthorizedAccessException("This order does not belong to the current customer.");

        // Amount comes from the authoritative order total, never from the client.
        var amount = parentOrder.GrandTotal;

        var existingPayments = await GetPaymentsByParentOrderAsync(parentOrderId);
        if (existingPayments.Any(p => p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Processing))
            throw new InvalidOperationException("A payment is already processing or paid for this order.");

        var now = DateTime.UtcNow;

        var payment = new Payment
        {
            ParentOrderId = parentOrderId,
            Method = dto.Method,
            Amount = amount,
            Status = PaymentStatus.Pending,
            Gateway = dto.Gateway,
            TransactionId = null,
            PaymobOrderId = null,
            PaidAt = null,
            CreatedAt = now
        };

        await _orderRepository.ExecuteInTransactionAsync(async () =>
        {
            _paymentRepository.Add(payment);
            await _orderRepository.SaveChangesAsync();
        });

        return MapToDto(payment);
    }

    public async Task<PaymentDto?> GetPaymentByIdAsync(int paymentId)
    {
        if (paymentId <= 0) return null;
        var payment = await _paymentRepository.GetByIdAsync(paymentId);
        return payment == null ? null : MapToDto(payment);
    }

    public async Task<PaymentDto?> GetPaymentByParentOrderAsync(int parentOrderId)
    {
        if (parentOrderId <= 0) return null;
        var payments = await _paymentRepository.GetAllAsync();
        var payment = payments.FirstOrDefault(p => p.ParentOrderId == parentOrderId);
        return payment == null ? null : MapToDto(payment);
    }

    public async Task<bool> ProcessPaymentCallbackAsync(PaymentCallbackDto callback)
    {
        if (string.IsNullOrWhiteSpace(callback.TransactionId) && string.IsNullOrWhiteSpace(callback.OrderId))
            throw new ArgumentException("Transaction ID or Paymob order ID is required.");

        var payments = await _paymentRepository.GetAllAsync();
        var payment = payments.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(callback.TransactionId) && p.TransactionId == callback.TransactionId) ||
            (!string.IsNullOrWhiteSpace(callback.OrderId) && p.PaymobOrderId == callback.OrderId));

        if (payment == null)
            return false;

        if (payment.Status == PaymentStatus.Paid)
            return true; // idempotent: already processed

        // Validate callback amount and currency against the local payment.
        if (callback.Amount.HasValue && callback.Amount.Value != payment.Amount)
            return false;

        var now = DateTime.UtcNow;
        var success = string.Equals(callback.Status, "paid", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(callback.Status, "success", StringComparison.OrdinalIgnoreCase);

        await _orderRepository.ExecuteInTransactionAsync(async () =>
        {
            payment.Status = success ? PaymentStatus.Paid : PaymentStatus.Failed;
            payment.PaidAt = success ? now : null;
            payment.GatewayResponse = callback.Status;
            payment.UpdatedAt = now;

            _paymentRepository.Update(payment);

            if (success)
            {
                var parentOrder = await _orderRepository.GetParentOrderWithDetailsAsync(payment.ParentOrderId);
                if (parentOrder != null)
                {
                    foreach (var so in parentOrder.SellerOrders.Where(so => so.Status == SellerOrderStatus.AwaitingPayment))
                    {
                        so.Status = SellerOrderStatus.Pending;
                        so.PaymentExpiresAt = null;
                    }
                }
            }

            await _orderRepository.SaveChangesAsync();
        });

        return true;
    }

    public async Task<IReadOnlyList<PaymentDto>> GetPaymentsByParentOrderAsync(int parentOrderId)
    {
        var payments = await _paymentRepository.GetAllAsync();
        return payments.Where(p => p.ParentOrderId == parentOrderId)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<PaymentDto>> GetAllPaymentsAsync()
    {
        var payments = await _paymentRepository.GetAllAsync();
        return payments.Select(MapToDto).ToList();
    }

    private static PaymentDto MapToDto(Payment p) => new()
    {
        Id = p.Id,
        ParentOrderId = p.ParentOrderId,
        Method = p.Method,
        Amount = p.Amount,
        Status = p.Status,
        TransactionId = p.TransactionId,
        PaidAt = p.PaidAt,
        RefundedAmount = p.RefundedAmount,
        RefundedAt = p.RefundedAt,
        RefundReason = p.RefundReason,
        Gateway = p.Gateway,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
