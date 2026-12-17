using System.ComponentModel.DataAnnotations;
using Souqly.Domain.Enums;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.ViewModels.CustomRequests;

public class CustomRequestDetailViewModel
{
    public int Id { get; set; }
    public Guid CustomerId { get; set; }
    public int StorefrontId { get; set; }
    public string? StorefrontName { get; set; }
    public int? ProductId { get; set; }
    public string? ProductName { get; set; }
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
    public int? ConvertedParentOrderId { get; set; }
    public List<string> ImagePaths { get; set; } = new();
}

public class CustomRequestCheckoutViewModel
{
    public int CustomRequestId { get; set; }
    public string? StorefrontName { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal QuotePrice { get; set; }
    public int QuotePrepDays { get; set; }
    public decimal DeliveryFee { get; set; } = 50m;
    public decimal CommissionRate { get; set; } = 0.10m;
    public decimal Total => QuotePrice + DeliveryFee;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a hub.")]
    public int HubId { get; set; }

    [Required]
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString();

    public List<HubOptionViewModel> AvailableHubs { get; set; } = new();
}

public class SellerQuoteViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Quote price must be greater than zero.")]
    public decimal QuotePrice { get; set; }

    [Range(1, 90, ErrorMessage = "Preparation days must be between 1 and 90.")]
    public int PrepDays { get; set; }
}

public class SellerDeclineCustomRequestViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "A decline reason is required.")]
    [StringLength(500, ErrorMessage = "Decline reason cannot exceed 500 characters.")]
    public string Reason { get; set; } = string.Empty;
}
