using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Gateways;

public interface IPaymentGateway
{
    /// <summary>True when the gateway has the credentials it needs to talk to the provider.</summary>
    bool IsConfigured { get; }

    Task<PaymentCheckoutSessionDto> CreateCheckoutSessionAsync(PaymentCheckoutRequestDto request);
    Task<PaymentCallbackDto> VerifyCallbackAsync(string rawBody, string signature);
    Task<bool> RefundAsync(string transactionId, decimal amount, string? reason = null);
    Task<string> GetPaymentStatusAsync(string transactionId);
}
