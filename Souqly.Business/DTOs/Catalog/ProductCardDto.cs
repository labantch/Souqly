
using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Catalog;

public class ProductCardDto
{
    public int Id { get; set; }

    public int StorefrontId { get; set; }

    public string StorefrontNameAr { get; set; } = string.Empty;

    public string StorefrontNameEn { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string? NameAr { get; set; }

    public string? NameEn { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public FulfillmentType FulfillmentType { get; set; }

    public int PrepDays { get; set; }

    public string? MainImagePath { get; set; }

    public double AverageRating { get; set; }

    public int ReviewsCount { get; set; }
}
