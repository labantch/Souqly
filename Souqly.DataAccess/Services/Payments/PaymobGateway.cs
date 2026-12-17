using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;

namespace Souqly.DataAccess.Services.Payments;

public class PaymobGateway : IPaymentGateway
{
    private readonly PaymobSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;

    public PaymobGateway(IOptions<PaymobSettings> settings, IHttpClientFactory httpClientFactory)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<string> CreateCheckoutSessionAsync(int parentOrderId, decimal amount, string currency,
        string callbackUrl, string cancelUrl, string? userId = null)
    {
        var client = _httpClientFactory.CreateClient();

        // Step 1: Authenticate to get API key
        var authResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/auth/tokens", new
        {
            api_key = _settings.ApiKey
        });

        authResponse.EnsureSuccessStatusCode();
        var authJson = await authResponse.Content.ReadAsStringAsync();
        var authDoc = JsonDocument.Parse(authJson);
        var token = authDoc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Paymob authentication failed: no token returned.");

        // Step 2: Create order
        var orderAmountInCents = (long)(amount * 100);
        var orderResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/ecommerce/orders", new
        {
            amount_cents = orderAmountInCents,
            currency = currency,
            payment_methods = new List<int> { int.Parse(_settings.IntegrationId) },
            items = new List<object>(),
            shipping_data = new
            {
                first_name = "Customer",
                last_name = "User",
                email = "customer@example.com",
                phone_number = "+201000000000",
                building = "N/A",
                street = "N/A",
                city = "Cairo",
                state = "Cairo",
                country = "EG",
                postal_code = "00000",
                extra_data = new { parent_order_id = parentOrderId }
            }
        });

        orderResponse.EnsureSuccessStatusCode();
        var orderJson = await orderResponse.Content.ReadAsStringAsync();
        var orderDoc = JsonDocument.Parse(orderJson);
        var orderId = orderDoc.RootElement.GetProperty("id").GetInt32();

        // Step 3: Create payment key
        var paymentKeyResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/acceptance/payment_keys", new
        {
            amount_cents = orderAmountInCents,
            expiration = 3600,
            order_id = orderId,
            billing_data = new
            {
                first_name = "Customer",
                last_name = "User",
                email = "customer@example.com",
                phone_number = "+201000000000",
                building = "N/A",
                street = "N/A",
                city = "Cairo",
                state = "Cairo",
                country = "EG",
                postal_code = "00000"
            },
            currency = currency,
            integration_id = int.Parse(_settings.IntegrationId),
            callback_url = callbackUrl,
            lock_order_when_paid = true,
            extra_data = new
            {
                parent_order_id = parentOrderId,
                user_id = userId ?? string.Empty
            }
        });

        paymentKeyResponse.EnsureSuccessStatusCode();
        var keyJson = await paymentKeyResponse.Content.ReadAsStringAsync();
        var keyDoc = JsonDocument.Parse(keyJson);
        var paymentToken = keyDoc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Paymob payment key creation failed: no token returned.");

        // Step 4: Return hosted checkout URL
        return $"{_settings.BaseUrl}/api/acceptance/iframes/{_settings.IframeId}?payment_token={paymentToken}";
    }

    public Task<PaymentCallbackDto> VerifyCallbackAsync(string rawBody, string signature)
    {
        // Paymob supplies the HMAC signature as a query parameter named "hmac"
        // over the 20 transaction notification fields concatenated in documented order.
        if (!TryVerifyHmac(rawBody, signature, out var callback))
        {
            return Task.FromResult(new PaymentCallbackDto { Status = "invalid_signature" });
        }

        return Task.FromResult(callback);
    }

    public async Task<bool> RefundAsync(string transactionId, decimal amount, string? reason = null)
    {
        var client = _httpClientFactory.CreateClient();

        // Authenticate
        var authResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/auth/tokens", new
        {
            api_key = _settings.ApiKey
        });
        authResponse.EnsureSuccessStatusCode();
        var authJson = await authResponse.Content.ReadAsStringAsync();
        var authDoc = JsonDocument.Parse(authJson);
        var token = authDoc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Paymob authentication failed.");

        // Refund transaction - Paymob expects amount_cents in the request body
        var amountInCents = (long)(amount * 100);
        var refundResponse = await client.PostAsync(
            $"{_settings.BaseUrl}/api/acceptance/refund/{transactionId}",
            new StringContent(
                JsonSerializer.Serialize(new { amount_cents = amountInCents }),
                Encoding.UTF8,
                "application/json"));

        return refundResponse.IsSuccessStatusCode;
    }

    public async Task<string> GetPaymentStatusAsync(string transactionId)
    {
        var client = _httpClientFactory.CreateClient();

        var authResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/auth/tokens", new
        {
            api_key = _settings.ApiKey
        });
        authResponse.EnsureSuccessStatusCode();
        var authJson = await authResponse.Content.ReadAsStringAsync();
        var authDoc = JsonDocument.Parse(authJson);
        var token = authDoc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Paymob authentication failed.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var statusResponse = await client.GetAsync($"{_settings.BaseUrl}/api/ecommerce/transactions/{transactionId}");
        statusResponse.EnsureSuccessStatusCode();
        var statusJson = await statusResponse.Content.ReadAsStringAsync();
        var statusDoc = JsonDocument.Parse(statusJson);

        var success = statusDoc.RootElement.TryGetProperty("success", out var s) && s.GetBoolean();
        return success ? "paid" : "failed";
    }

    private bool TryVerifyHmac(string rawBody, string signature, out PaymentCallbackDto callback)
    {
        callback = new PaymentCallbackDto();

        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        PaymentCallbackDto? parsed = null;
        try
        {
            var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;

            if (!root.TryGetProperty("obj", out var obj))
            {
                return false;
            }

            // Extract all 20 fields in Paymob-documented order, without separators.
            // Booleans are "true"/"false"; null or missing values are empty string.
            var amountCents = GetFieldValue(obj, "amount_cents");
            var createdAt = GetFieldValue(obj, "created_at");
            var currency = GetFieldValue(obj, "currency");
            var errorOccured = GetFieldValue(obj, "error_occured");
            var hasParentTransaction = GetFieldValue(obj, "has_parent_transaction");
            var id = GetFieldValue(obj, "id");
            var integrationId = GetFieldValue(obj, "integration_id");
            var is3dSecure = GetFieldValue(obj, "is_3d_secure");
            var isAuth = GetFieldValue(obj, "is_auth");
            var isCapture = GetFieldValue(obj, "is_capture");
            var isRefunded = GetFieldValue(obj, "is_refunded");
            var isStandalonePayment = GetFieldValue(obj, "is_standalone_payment");
            var isVoided = GetFieldValue(obj, "is_voided");
            var orderId = GetNestedFieldValue(obj, "order", "id");
            var owner = GetFieldValue(obj, "owner");
            var pending = GetFieldValue(obj, "pending");
            var sourceDataPan = GetNestedFieldValue(obj, "source_data", "pan");
            var sourceDataSubType = GetNestedFieldValue(obj, "source_data", "sub_type");
            var sourceDataType = GetNestedFieldValue(obj, "source_data", "type");
            var success = GetFieldValue(obj, "success");

            // Concatenate in exact documented order, no separators.
            var hmacMessage = string.Concat(
                amountCents, createdAt, currency, errorOccured, hasParentTransaction,
                id, integrationId, is3dSecure, isAuth, isCapture, isRefunded,
                isStandalonePayment, isVoided, orderId, owner, pending,
                sourceDataPan, sourceDataSubType, sourceDataType, success);

            var expectedHmac = ComputeHmac(hmacMessage);

            // Timing-safe comparison
            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(expectedHmac),
                    Encoding.UTF8.GetBytes(signature)))
            {
                return false;
            }

            var successBool = string.Equals(success, "true", StringComparison.OrdinalIgnoreCase);
            var amountCentsDecimal = decimal.TryParse(amountCents, out var ac) ? ac : 0m;

            parsed = new PaymentCallbackDto
            {
                TransactionId = id,
                Status = successBool ? "paid" : "failed",
                Amount = amountCentsDecimal / 100m,
                Currency = currency,
                Signature = signature,
                OrderId = orderId
            };
        }
        catch
        {
            return false;
        }

        callback = parsed!;
        return true;
    }

    private static string GetFieldValue(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
            return string.Empty;

        return prop.ValueKind switch
        {
            JsonValueKind.String => prop.GetString() ?? string.Empty,
            JsonValueKind.Number => prop.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => prop.GetRawText()
        };
    }

    private static string GetNestedFieldValue(JsonElement obj, string parentName, string childName)
    {
        if (!obj.TryGetProperty(parentName, out var parent) || parent.ValueKind == JsonValueKind.Null)
            return string.Empty;

        if (!parent.TryGetProperty(childName, out var child) || child.ValueKind == JsonValueKind.Null)
            return string.Empty;

        return child.ValueKind switch
        {
            JsonValueKind.String => child.GetString() ?? string.Empty,
            JsonValueKind.Number => child.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => child.GetRawText()
        };
    }

    private string ComputeHmac(string message)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_settings.HmacSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }
}
