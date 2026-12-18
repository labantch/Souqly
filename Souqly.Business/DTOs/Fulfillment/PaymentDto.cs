using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Fulfillment;

public class PaymentDto
{
    public int Id { get; set; }
    public int ParentOrderId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? TransactionId { get; set; }
    public DateTime? PaidAt { get; set; }
    public decimal RefundedAmount { get; set; }
    public DateTime? RefundedAt { get; set; }
    public string? RefundReason { get; set; }
    public string? Gateway { get; set; }
    public string? PaymobOrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreatePaymentDto
{
    public int ParentOrderId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public string? Gateway { get; set; }
}

public class PaymentCallbackDto
{
    public string? TransactionId { get; set; }
    public string? Status { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public string? Signature { get; set; }
    public string? OrderId { get; set; }
    public string? MerchantOrderId { get; set; }
    public bool? Pending { get; set; }
}

/// <summary>Everything the gateway needs to open a hosted checkout for one parent order.</summary>
public class PaymentCheckoutRequestDto
{
    public int ParentOrderId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string CallbackUrl { get; set; } = string.Empty;
    public string CancelUrl { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    /// <summary>Server-to-server webhook URL the gateway posts the payment result to (Kashier).</summary>
    public string? WebhookUrl { get; set; }
    /// <summary>Maximum number of card failure attempts allowed per hosted session.</summary>
    public int MaxFailureAttempts { get; set; } = 3;
}

/// <summary>The hosted checkout URL plus the gateway order reference, which must be stored so callbacks can be matched.</summary>
public class PaymentCheckoutSessionDto
{
    public string CheckoutUrl { get; set; } = string.Empty;
    public string PaymobOrderId { get; set; } = string.Empty;
    /// <summary>Gateway-specific session id (Kashier), when the provider returns one.</summary>
    public string? GatewaySessionId { get; set; }
    /// <summary>Unique order reference sent to the gateway; comes back as merchantOrderId on callbacks.</summary>
    public string? OrderReference { get; set; }
}
