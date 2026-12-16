using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Orders;

public class CustomRequestDto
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
    public string? StorefrontName { get; set; }
    public string? ProductName { get; set; }
    public int? ConvertedParentOrderId { get; set; }
    public ICollection<string> ImagePaths { get; set; } = new List<string>();
}
