
using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Catalog;

public class PublicProductDetailsDto
{
    public int Id { get; set; }

    public int StorefrontId { get; set; }

    public string StorefrontNameAr { get; set; } = string.Empty;

    public string StorefrontNameEn { get; set; } = string.Empty;

    public bool StorefrontAcceptsCustomRequests { get; set; }

    public int CategoryId { get; set; }

    public string CategoryNameAr { get; set; } = string.Empty;

    public string CategoryNameEn { get; set; } = string.Empty;

    public string? NameAr { get; set; }

    public string? NameEn { get; set; }

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public FulfillmentType FulfillmentType { get; set; }

    public int PrepDays { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public List<string> ImagePaths { get; set; } = new();

    public List<(string Name, string Value)> Attributes { get; set; } = new();

    public double AverageRating { get; set; }

    public int ReviewsCount { get; set; }
}
