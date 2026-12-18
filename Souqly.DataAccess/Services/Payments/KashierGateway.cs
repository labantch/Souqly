using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;

namespace Souqly.DataAccess.Services.Payments;

/// <summary>
/// Kashier payment gateway (Egypt). Uses the Payment Sessions API for the hosted
/// checkout and SHA256-HMAC signatures for callbacks.
/// Docs: https://developers.kashier.io/docs/accept-payments/payment-sessions
/// </summary>
public class KashierGateway : IPaymentGateway
{
    private readonly KashierSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;

    public KashierGateway(IOptions<KashierSettings> settings, IHttpClientFactory httpClientFactory)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
    }

    public bool IsConfigured => _settings.IsConfigured;

    public async Task<PaymentCheckoutSessionDto> CreateCheckoutSessionAsync(PaymentCheckoutRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsConfigured)
            throw new InvalidOperationException("Online payment is not configured yet. Add your Kashier API key, secret key and merchant id.");

        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.", nameof(request));

        var client = _httpClientFactory.CreateClient();

        // Kashier requires a public redirect URL: localhost is rejected ("merchantRedirect" must be a valid URL).
        if (!Uri.TryCreate(request.CallbackUrl, UriKind.Absolute, out var callbackUri) ||
            callbackUri.IsLoopback)
        {
            throw new InvalidOperationException(
                "The payment redirect URL must be a public URL. Set App:PublicBaseUrl to your public URL (for example an ngrok or Cloudflare tunnel in development).");
        }

        // The order reference must be unique for every payment request, and Kashier sends it
        // back as merchantOrderId on the webhook. Keep the parent order id as the prefix so a
        // callback can still be matched to its payment.
        var orderReference = $"{request.ParentOrderId}-{Guid.NewGuid():N}";
        var attemptCount = Math.Max(1, request.MaxFailureAttempts);

        using var message = new HttpRequestMessage(HttpMethod.Post, $"{_settings.BaseUrl}/v3/payment/sessions")
        {
            Content = JsonBody(new
            {
                merchantId = _settings.MerchantId,
                amount = request.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                currency = string.IsNullOrWhiteSpace(request.Currency) ? _settings.Currency : request.Currency,
                order = orderReference,
                // Send the URL as-is: JSON escaping is handled by the serializer, and
                // double-encoding it makes Kashier reject it ("must be a valid URL").
                merchantRedirect = request.CallbackUrl,
                // Server-to-server notification, so the payment is confirmed even if the browser never returns.
                serverWebhook = string.IsNullOrWhiteSpace(request.WebhookUrl) ? null : request.WebhookUrl,
                paymentType = "credit",
                type = "one-time",
                allowedMethods = "card,wallet",
                display = "en",
                description = $"Souqly order #{request.ParentOrderId}",
                expireAt = DateTime.UtcNow.AddMinutes(30).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", System.Globalization.CultureInfo.InvariantCulture),
                maxFailureAttempts = attemptCount,
                manualCapture = false,
                failureRedirect = false,
                interactionSource = "ECOMMERCE",
                customer = new
                {
                    email = string.IsNullOrWhiteSpace(request.CustomerEmail) ? "customer@souqly.com" : request.CustomerEmail,
                    reference = request.UserId ?? string.Empty
                }
            })
        };
        message.Headers.Authorization = new AuthenticationHeaderValue(_settings.SecretKey);
        message.Headers.Add("api-key", _settings.ApiKey);

        var response = await client.SendAsync(message);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Kashier payment session failed ({(int)response.StatusCode}): {body}");

        using var doc = JsonDocument.Parse(body);
        var sessionUrl = FindString(doc.RootElement, "sessionUrl")
            ?? throw new InvalidOperationException("Kashier did not return a session URL.");
        var sessionId = FindString(doc.RootElement, "sessionId")
            ?? FindString(doc.RootElement, "_id")
            ?? string.Empty;

        return new PaymentCheckoutSessionDto
        {
            CheckoutUrl = sessionUrl,
            PaymobOrderId = sessionId,
            GatewaySessionId = sessionId,
            OrderReference = orderReference
        };
    }

    public Task<PaymentCallbackDto> VerifyCallbackAsync(string rawBody, string signature)
    {
        if (!TryVerifySignature(rawBody, signature, out var callback))
            return Task.FromResult(new PaymentCallbackDto { Status = "invalid_signature" });

        return Task.FromResult(callback);
    }

    public async Task<bool> RefundAsync(string transactionId, decimal amount, string? reason = null)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            throw new ArgumentException("Transaction id is required.", nameof(transactionId));

        var client = _httpClientFactory.CreateClient();

        using var message = new HttpRequestMessage(HttpMethod.Put, $"{_settings.BaseUrl}/v3/orders/{transactionId}")
        {
            Content = JsonBody(new
            {
                apiOperation = "REFUND",
                amount = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
            })
        };
        message.Headers.Authorization = new AuthenticationHeaderValue(_settings.SecretKey);

        var response = await client.SendAsync(message);
        return response.IsSuccessStatusCode;
    }

    public async Task<string> GetPaymentStatusAsync(string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            throw new ArgumentException("Transaction id is required.", nameof(transactionId));

        var client = _httpClientFactory.CreateClient();

        // The stored gateway reference for Kashier is the payment session id.
        using var message = new HttpRequestMessage(HttpMethod.Get, $"{_settings.BaseUrl}/v3/payment/sessions/{transactionId}/payment");
        message.Headers.Authorization = new AuthenticationHeaderValue(_settings.SecretKey);

        var response = await client.SendAsync(message);
        if (!response.IsSuccessStatusCode)
            return "unknown";

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var status = FindString(doc.RootElement, "status") ?? "";
        return status.ToUpperInvariant() switch
        {
            "SUCCESS" or "CAPTURED" or "PAID" => "paid",
            "PENDING" or "AUTHORIZED" => "pending",
            "FAILED" or "FAILURE" or "DECLINED" => "failed",
            "REFUNDED" => "refunded",
            _ => status.ToLowerInvariant()
        };
    }

    private bool TryVerifySignature(string rawBody, string signature, out PaymentCallbackDto callback)
    {
        callback = new PaymentCallbackDto();

        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(_settings.ApiKey))
            return false;

        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("data", out var data))
                return false;

            if (!data.TryGetProperty("signatureKeys", out var keysElement) || keysElement.ValueKind != JsonValueKind.Array)
                return false;

            var keys = keysElement.EnumerateArray()
                .Select(k => k.GetString())
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(k => k!)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();

            var payload = new StringBuilder();
            foreach (var key in keys)
            {
                if (!data.TryGetProperty(key, out var value))
                    continue;

                if (payload.Length > 0) payload.Append('&');
                payload.Append(key).Append('=').Append(Uri.EscapeDataString(ElementToString(value)));
            }

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_settings.ApiKey));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload.ToString()));
            var expected = Convert.ToHexString(hash).ToLowerInvariant();

            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(expected),
                    Encoding.UTF8.GetBytes(signature.ToLowerInvariant())))
                return false;

            var status = GetString(data, "status") ?? "";
            var success = string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase);
            var pending = string.Equals(status, "PENDING", StringComparison.OrdinalIgnoreCase);
            var amount = GetString(data, "amount");

            callback = new PaymentCallbackDto
            {
                TransactionId = GetString(data, "transactionId"),
                OrderId = GetString(data, "merchantOrderId"),
                MerchantOrderId = GetString(data, "merchantOrderId"),
                Status = success ? "paid" : pending ? "pending" : "failed",
                Pending = pending,
                Amount = decimal.TryParse(amount, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var parsedAmount) ? parsedAmount : null,
                Currency = GetString(data, "currency"),
                Signature = signature
            };

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Kashier rejects requests whose JSON content type carries a charset
    /// ("application/json; charset=utf-8" comes back as 403), so send plain application/json.
    /// </summary>
    private static StringContent JsonBody(object value)
    {
        var content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return content;
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
            ? ElementToString(value)
            : null;

    private static string ElementToString(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString() ?? string.Empty,
        JsonValueKind.Number => value.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        // Kashier hashes null values as an empty string.
        JsonValueKind.Null => string.Empty,
        _ => value.GetRawText()
    };

    /// <summary>Finds the first string property with this name anywhere in the JSON tree.</summary>
    private static string? FindString(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.String)
                    return property.Value.GetString();

                var nested = FindString(property.Value, name);
                if (nested != null) return nested;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindString(item, name);
                if (nested != null) return nested;
            }
        }

        return null;
    }
}
