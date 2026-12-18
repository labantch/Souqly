using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Souqly.Presentation.Services;

/// <summary>
/// Anonymous shoppers keep their basket in a small HttpOnly cookie.
/// When they sign in, the lines are merged into their database cart.
/// </summary>
public static class GuestCart
{
    public const string CookieName = "souqly_guest_cart";
    private const int MaxLines = 30;
    private const int MaxQuantity = 99;

    public sealed record Line(int ProductId, int Quantity);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<Line> Read(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(CookieName, out var raw) || string.IsNullOrWhiteSpace(raw))
            return Array.Empty<Line>();

        try
        {
            var lines = JsonSerializer.Deserialize<List<Line>>(raw, JsonOptions) ?? [];
            return lines
                .Where(l => l.ProductId > 0 && l.Quantity > 0)
                .GroupBy(l => l.ProductId)
                .Select(g => new Line(g.Key, Math.Min(MaxQuantity, g.Sum(x => x.Quantity))))
                .Take(MaxLines)
                .ToList();
        }
        catch (JsonException)
        {
            return Array.Empty<Line>();
        }
    }

    public static void Write(HttpRequest request, HttpResponse response, IEnumerable<Line> lines)
    {
        var normalized = lines
            .Where(l => l.ProductId > 0 && l.Quantity > 0)
            .Select(l => new Line(l.ProductId, Math.Min(l.Quantity, MaxQuantity)))
            .Take(MaxLines)
            .ToList();

        if (normalized.Count == 0)
        {
            Clear(request, response);
            return;
        }

        response.Cookies.Append(CookieName, JsonSerializer.Serialize(normalized, JsonOptions), Options(request));
    }

    public static void Add(HttpRequest request, HttpResponse response, int productId, int quantity, int maxStock)
    {
        var lines = Read(request).ToList();
        var existing = lines.FirstOrDefault(l => l.ProductId == productId);
        var cap = Math.Max(1, Math.Min(maxStock, MaxQuantity));

        if (existing != null)
        {
            lines = lines
                .Where(l => l.ProductId != productId)
                .Append(existing with { Quantity = Math.Min(cap, existing.Quantity + quantity) })
                .ToList();
        }
        else
        {
            lines.Add(new Line(productId, Math.Min(cap, quantity)));
        }

        Write(request, response, lines);
    }

    public static void Update(HttpRequest request, HttpResponse response, int productId, int quantity, int maxStock)
    {
        var lines = Read(request)
            .Select(l => l.ProductId == productId
                ? l with { Quantity = Math.Clamp(quantity, 1, Math.Max(1, Math.Min(maxStock, MaxQuantity))) }
                : l)
            .ToList();

        Write(request, response, lines);
    }

    public static void Remove(HttpRequest request, HttpResponse response, int productId) =>
        Write(request, response, Read(request).Where(l => l.ProductId != productId));

    public static void Clear(HttpRequest request, HttpResponse response) =>
        response.Cookies.Delete(CookieName, Options(request));

    private static CookieOptions Options(HttpRequest request) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = request.IsHttps,
        Path = "/",
        MaxAge = TimeSpan.FromDays(30),
        IsEssential = true
    };
}
