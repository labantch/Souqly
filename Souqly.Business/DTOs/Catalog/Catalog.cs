using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Catalog;

public class ProductFilterDto
{
    public string? Keyword { get; set; }

    public int? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public int? GovernorateId { get; set; }

    public FulfillmentType? FulfillmentType { get; set; }

    /// <summary>
    /// relevance | price_asc | price_desc | newest
    /// </summary>
    public string SortBy { get; set; } = "relevance";

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 12;
}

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

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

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