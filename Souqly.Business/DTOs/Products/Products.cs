using Microsoft.AspNetCore.Http;
using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Products;

public class ProductAttributeInputDto
{
    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}

public class ProductDto
{
    public int Id { get; set; }

    public int StorefrontId { get; set; }

    public int CategoryId { get; set; }

    public string? NameAr { get; set; }

    public string? NameEn { get; set; }

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public ProductStatus Status { get; set; }

    public FulfillmentType FulfillmentType { get; set; }

    public int PrepDays { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public string? RejectReason { get; set; }

    public bool IsHidden { get; set; }

    public List<string> ImagePaths { get; set; } = new();

    public List<ProductAttributeInputDto> Attributes { get; set; } = new();
}

public class CreateProductDto
{
    public int StorefrontId { get; set; }

    public int CategoryId { get; set; }

    public string? NameAr { get; set; }

    public string? NameEn { get; set; }

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public FulfillmentType FulfillmentType { get; set; }

    public int PrepDays { get; set; } = 1;

    public bool AcceptsCustomRequests { get; set; }

    public bool SubmitForApproval { get; set; }

    public List<IFormFile>? Images { get; set; }

    public List<ProductAttributeInputDto> Attributes { get; set; } = new();
}

public class UpdateProductDto
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public string? NameAr { get; set; }

    public string? NameEn { get; set; }

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public FulfillmentType FulfillmentType { get; set; }

    public int PrepDays { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public bool SubmitForApproval { get; set; }

    public List<IFormFile>? NewImages { get; set; }

    public List<int> RemovedImageIds { get; set; } = new();

    public List<ProductAttributeInputDto> Attributes { get; set; } = new();
}