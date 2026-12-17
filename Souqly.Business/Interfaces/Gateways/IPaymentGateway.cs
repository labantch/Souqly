using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Gateways;

public interface IPaymentGateway
{
    Task<string> CreateCheckoutSessionAsync(int parentOrderId, decimal amount, string currency,
        string callbackUrl, string cancelUrl, string? userId = null);
    Task<PaymentCallbackDto> VerifyCallbackAsync(string rawBody, string signature);
    Task<bool> RefundAsync(string transactionId, decimal amount, string? reason = null);
    Task<string> GetPaymentStatusAsync(string transactionId);
}
