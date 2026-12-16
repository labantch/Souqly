
using Microsoft.AspNetCore.Http;
using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Products;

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
