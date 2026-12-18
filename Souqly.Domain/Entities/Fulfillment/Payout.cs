using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Domain.Entities.Fulfillment;

public class Payout
{
    public int Id { get; set; }
    public int StorefrontId { get; set; }
    public decimal Amount { get; set; }
    public string? Method { get; set; }
    public PayoutStatus Status { get; set; }
    public string? Reference { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public Guid? ProcessedByUserId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Storefront Storefront { get; set; } = null!;
    public ICollection<PayoutItem> PayoutItems { get; set; } = new List<PayoutItem>();
}