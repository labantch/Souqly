namespace Souqly.DataAccess.Services.Payments;

public class PaymobSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string HmacSecret { get; set; } = string.Empty;
    public string IntegrationId { get; set; } = string.Empty;
    public string IframeId { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://acceptance.paymob.com";
    public string CallbackPath { get; set; } = "/customer/payments/paymob-callback";
    public string RedirectUrl { get; set; } = "/customer/payments/result";
    public string Currency { get; set; } = "EGP";

    /// <summary>True when every value the gateway needs has been provided.</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(HmacSecret) &&
        int.TryParse(IntegrationId, out _) &&
        int.TryParse(IframeId, out _);
}
