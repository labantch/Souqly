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

    public bool IsConfigured => _settings.IsConfigured;

    public async Task<PaymentCheckoutSessionDto> CreateCheckoutSessionAsync(PaymentCheckoutRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsConfigured)
            throw new InvalidOperationException("Online payment is not configured yet. Add your Paymob API key, integration id, iframe id and HMAC secret.");

        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.", nameof(request));

        var client = _httpClientFactory.CreateClient();
        var apiToken = await AuthenticateAsync(client);

        var amountCents = ToCents(request.Amount);
        var integrationId = int.Parse(_settings.IntegrationId);
        var iframeId = int.Parse(_settings.IframeId);
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? _settings.Currency : request.Currency;

        var (firstName, lastName) = SplitName(request.CustomerName);
        var billingData = new
        {
            first_name = firstName,
            last_name = lastName,
            email = string.IsNullOrWhiteSpace(request.CustomerEmail) ? "customer@souqly.com" : request.CustomerEmail,
            phone_number = NormalizePhone(request.CustomerPhone),
            street = string.IsNullOrWhiteSpace(request.ShippingAddress) ? "N/A" : request.ShippingAddress,
            building = "N/A",
            floor = "N/A",
            apartment = "N/A",
            city = "Cairo",
            state = "Cairo",
            country = "EG",
            postal_code = "00000"
        };

        // Step 1: register the order on Paymob.
        var orderResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/ecommerce/orders", new
        {
            amount_cents = amountCents,
            currency,
            delivery_needed = false,
            payment_methods = new List<int> { integrationId },
            items = new List<object>(),
            shipping_data = billingData,
            extra_data = new
            {
                parent_order_id = request.ParentOrderId,
                user_id = request.UserId ?? string.Empty
            }
        });

        var orderJson = await ReadOrThrowAsync(orderResponse, "Paymob order creation failed");
        using var orderDoc = JsonDocument.Parse(orderJson);
        var paymobOrderId = orderDoc.RootElement.GetProperty("id").GetInt32().ToString();

        // Step 2: create the payment key that the hosted iframe uses.
        var keyResponse = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/acceptance/payment_keys", new
        {
            amount_cents = amountCents,
            expiration = 3600,
            order_id = int.Parse(paymobOrderId),
            billing_data = billingData,
            currency,
            integration_id = integrationId,
            lock_order_when_paid = true,
            callback_url = request.CallbackUrl,
            extra_data = new
            {
                parent_order_id = request.ParentOrderId,
                user_id = request.UserId ?? string.Empty
            }
        });

        var keyJson = await ReadOrThrowAsync(keyResponse, "Paymob payment key creation failed");
        using var keyDoc = JsonDocument.Parse(keyJson);
        var paymentToken = keyDoc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Paymob payment key creation failed: no token returned.");

        return new PaymentCheckoutSessionDto
        {
            CheckoutUrl = $"{_settings.BaseUrl}/api/acceptance/iframes/{iframeId}?payment_token={paymentToken}",
            PaymobOrderId = paymobOrderId
        };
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
        if (string.IsNullOrWhiteSpace(transactionId))
            throw new ArgumentException("Transaction id is required.", nameof(transactionId));

        var client = _httpClientFactory.CreateClient();
        var apiToken = await AuthenticateAsync(client);

        using var message = new HttpRequestMessage(HttpMethod.Post, $"{_settings.BaseUrl}/api/acceptance/refund")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new
                {
                    transaction_id = transactionId,
                    amount_cents = ToCents(amount)
                }),
                Encoding.UTF8,
                "application/json")
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);

        var response = await client.SendAsync(message);
        return response.IsSuccessStatusCode;
    }

    public async Task<string> GetPaymentStatusAsync(string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            throw new ArgumentException("Transaction id is required.", nameof(transactionId));

        var client = _httpClientFactory.CreateClient();
        var apiToken = await AuthenticateAsync(client);

        using var message = new HttpRequestMessage(HttpMethod.Get,
            $"{_settings.BaseUrl}/api/acceptance/transactions/{transactionId}");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);

        var response = await client.SendAsync(message);
        if (!response.IsSuccessStatusCode)
            return "unknown";

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        var isRefunded = root.TryGetProperty("is_refunded", out var refunded) && refunded.ValueKind == JsonValueKind.True;
        var success = root.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
        var pending = root.TryGetProperty("pending", out var p) && p.ValueKind == JsonValueKind.True;

        if (isRefunded) return "refunded";
        if (pending) return "pending";
        return success ? "paid" : "failed";
    }

    private async Task<string> AuthenticateAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync($"{_settings.BaseUrl}/api/auth/tokens", new
        {
            api_key = _settings.ApiKey
        });

        var json = await ReadOrThrowAsync(response, "Paymob authentication failed");
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Paymob authentication failed: no token returned.");
    }

    private static async Task<string> ReadOrThrowAsync(HttpResponseMessage response, string message)
    {
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"{message} ({(int)response.StatusCode}): {body}");
        return body;
    }

    private static long ToCents(decimal amount) =>
        checked((long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero));

    private static (string First, string Last) SplitName(string? fullName)
    {
        var parts = (fullName ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => ("Customer", "Souqly"),
            1 => (parts[0], "Souqly"),
            _ => (parts[0], string.Join(' ', parts[1..]))
        };
    }

    private static string NormalizePhone(string? phone)
    {
        var value = (phone ?? "").Trim();
        if (value.Length == 0) return "+201000000000";
        if (value.StartsWith("+")) return value;
        if (value.StartsWith("00")) return "+" + value[2..];
        if (value.StartsWith("01")) return "+20" + value[1..];
        if (value.StartsWith("1") && value.Length == 10) return "+20" + value;
        return value;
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
            var pendingBool = string.Equals(pending, "true", StringComparison.OrdinalIgnoreCase);
            var amountCentsDecimal = decimal.TryParse(amountCents, out var ac) ? ac : 0m;

            parsed = new PaymentCallbackDto
            {
                TransactionId = id,
                Status = successBool ? "paid" : pendingBool ? "pending" : "failed",
                Pending = pendingBool,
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
