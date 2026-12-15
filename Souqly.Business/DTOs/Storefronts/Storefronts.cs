using Microsoft.AspNetCore.Http;
using Souqly.Business.DTOs.Catalog;

namespace Souqly.Business.DTOs.Storefronts;

public class StorefrontDto
{
    public int Id { get; set; }

    public Guid SellerUserId { get; set; }

    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public string? LogoPath { get; set; }

    public string? BannerPath { get; set; }

    public string Status { get; set; } = string.Empty;

    public bool AcceptsCustomRequests { get; set; }
}

public class PublicStorefrontDto
{
    public int Id { get; set; }

    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public string? LogoPath { get; set; }

    public string? BannerPath { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public List<ProductCardDto> Products { get; set; } = new();
}

public class UpdateStorefrontDto
{
    public int Id { get; set; }

    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public string? LogoPath { get; set; }

    public string? BannerPath { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public IFormFile? LogoFile { get; set; }

    public IFormFile? BannerFile { get; set; }
}