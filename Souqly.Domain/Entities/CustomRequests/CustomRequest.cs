using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Enums;

namespace Souqly.Domain.Entities.CustomRequests;

public class CustomRequest
{
    public int Id { get; set; }
    public Guid CustomerId { get; set; }
    public int StorefrontId { get; set; }
    public int? ProductId { get; set; }
    public string Description { get; set; } = null!;
    public int Quantity { get; set; }
    public DateTime? WantedByDate { get; set; }
    public CustomRequestStatus Status { get; set; }
    public decimal? QuotePrice { get; set; }
    public int? QuotePrepDays { get; set; }
    public string? DeclineReason { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime ResponseDueAt { get; set; }
    public DateTime? QuoteValidUntil { get; set; }

    public Storefront Storefront { get; set; } = null!;
    public Product? Product { get; set; }
    public ICollection<CustomRequestImage> CustomRequestImages { get; set; } = new List<CustomRequestImage>();
    public object Customer { get; set; }
}
