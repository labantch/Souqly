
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

    public string SortBy { get; set; } = "relevance";

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 12;
}
