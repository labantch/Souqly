using Microsoft.AspNetCore.Http;
using Souqly.Business.DTOs.Storefronts;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Business.Services.Catalog;

public class StorefrontService : IStorefrontService
{
    private const long MaxImageSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly IGenericRepository<Storefront, int> _storefrontRepository;

    public StorefrontService(IGenericRepository<Storefront, int> storefrontRepository)
    {
        _storefrontRepository = storefrontRepository;
    }

    public async Task<StorefrontDto?> GetByIdAsync(int id)
    {
        var storefront = await _storefrontRepository.GetByIdAsync(id);

        if (storefront == null || storefront.IsDeleted)
            return null;

        return MapToDto(storefront);
    }

    public async Task<StorefrontDto?> GetBySellerUserIdAsync(Guid sellerUserId)
    {
        var all = await _storefrontRepository.GetAllAsync();
        var storefront = all.FirstOrDefault(s => !s.IsDeleted && s.SellerUserId == sellerUserId);

        if (storefront == null)
            return null;

        return MapToDto(storefront);
    }

    public async Task UpdateAsync(UpdateStorefrontDto dto, Guid sellerUserId, string webRootPath)
    {
        var storefront = await _storefrontRepository.GetByIdAsync(dto.Id);

        if (storefront == null || storefront.IsDeleted)
            throw new Exception("Storefront not found.");

        if (storefront.SellerUserId != sellerUserId)
            throw new Exception("You are not authorized to update this storefront.");

        if (string.IsNullOrWhiteSpace(dto.NameAr) && string.IsNullOrWhiteSpace(dto.NameEn))
            throw new Exception("At least one storefront name (Arabic or English) is required.");

        ValidateImage(dto.LogoFile);
        ValidateImage(dto.BannerFile);

        storefront.NameAr = dto.NameAr.Trim();
        storefront.NameEn = dto.NameEn.Trim();
        storefront.DescriptionAr = dto.DescriptionAr?.Trim();
        storefront.DescriptionEn = dto.DescriptionEn?.Trim();
        storefront.AcceptsCustomRequests = dto.AcceptsCustomRequests;

        if (!string.IsNullOrWhiteSpace(dto.LogoPath))
            storefront.LogoPath = dto.LogoPath.Trim();

        if (!string.IsNullOrWhiteSpace(dto.BannerPath))
            storefront.BannerPath = dto.BannerPath.Trim();

        if (dto.LogoFile != null)
            storefront.LogoPath = await SaveImageAsync(dto.LogoFile, webRootPath);

        if (dto.BannerFile != null)
            storefront.BannerPath = await SaveImageAsync(dto.BannerFile, webRootPath);

        _storefrontRepository.Update(storefront);
        await _storefrontRepository.SaveAsync();
    }

    private static void ValidateImage(IFormFile? file)
    {
        if (file == null) return;

        if (file.Length == 0 || file.Length > MaxImageSizeBytes)
            throw new Exception("Each image must be between 1 byte and 5 MB.");

        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext))
            throw new Exception("Only JPG, PNG, and WebP images are allowed.");
    }

    private static async Task<string> SaveImageAsync(IFormFile file, string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "uploads", "storefronts");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/storefronts/{fileName}";
    }

    private static StorefrontDto MapToDto(Storefront s) => new()
    {
        Id = s.Id,
        SellerUserId = s.SellerUserId,
        NameAr = s.NameAr,
        NameEn = s.NameEn,
        DescriptionAr = s.DescriptionAr,
        DescriptionEn = s.DescriptionEn,
        LogoPath = s.LogoPath,
        BannerPath = s.BannerPath,
        Status = s.Status,
        AcceptsCustomRequests = s.AcceptsCustomRequests
    };
}