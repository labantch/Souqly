
using Microsoft.AspNetCore.Http;

namespace Souqly.Business.DTOs.Storefronts;

public class UpdateStorefrontDto
{
    public int Id { get; set; }

    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public string? LogoPath { get; set; }
    public string? BannerPath { get; set; }
    public IFormFile? LogoFile { get; set; }

    public IFormFile? BannerFile { get; set; }
}
