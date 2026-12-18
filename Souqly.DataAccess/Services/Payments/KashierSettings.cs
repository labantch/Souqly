namespace Souqly.DataAccess.Services.Payments;

/// <summary>Kashier (Egypt) payment gateway configuration. Test hosts are prefixed with "test-".</summary>
public class KashierSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://test-api.kashier.io";
    public string Currency { get; set; } = "EGP";
    public string CallbackPath { get; set; } = "/customer/payments/paymob-callback";
    public string RedirectUrl { get; set; } = "/customer/payments/result";

    /// <summary>True when every value needed to create a payment session has been provided.</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(SecretKey) &&
        !string.IsNullOrWhiteSpace(MerchantId);
}
