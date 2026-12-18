using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IPaymentService
{
    Task<PaymentDto> CreatePaymentAsync(int parentOrderId, Guid customerId, CreatePaymentDto dto);
    Task AttachGatewayOrderAsync(int paymentId, string paymobOrderId);
    Task<PaymentDto?> GetPaymentByIdAsync(int paymentId);
    Task<PaymentDto?> GetPaymentByParentOrderAsync(int parentOrderId);
    Task<bool> ProcessPaymentCallbackAsync(PaymentCallbackDto callback);
    Task<IReadOnlyList<PaymentDto>> GetPaymentsByParentOrderAsync(int parentOrderId);
    Task<IReadOnlyList<PaymentDto>> GetAllPaymentsAsync();
}
