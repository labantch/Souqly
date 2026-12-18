
using Microsoft.AspNetCore.Http;
using Souqly.Business.DTOs.Storefronts;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Business.Services.Catalog;

public class StorefrontService : IStorefrontService
{
    private const long MaxImageSizeBytes = 5 * 1024 * 1024;

    private const int MaxNameLength = 150;

    private const string UploadFolderName = "storefronts";

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

    private readonly IGenericRepository<Storefront, int> _storefrontRepository;

    public StorefrontService(
        IGenericRepository<Storefront, int> storefrontRepository)
    {
        _storefrontRepository = storefrontRepository;
    }

    // Get storefront by ID
    public async Task<StorefrontDto?> GetByIdAsync(int id)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        var storefront = await _storefrontRepository.GetByIdAsync(id);

        if (storefront == null || storefront.IsDeleted)
            return null;

        return MapToDto(storefront);
    }

    // Get storefront by seller ID
    public async Task<StorefrontDto?> GetBySellerUserIdAsync(Guid sellerUserId)
    {
        if (sellerUserId == Guid.Empty)
            throw new ArgumentException("Invalid seller ID.", nameof(sellerUserId));

        var storefronts = await _storefrontRepository.GetAllAsync();

        var storefront = storefronts.FirstOrDefault(s =>
            !s.IsDeleted &&
            s.SellerUserId == sellerUserId);

        return storefront == null ? null : MapToDto(storefront);
    }

    public async Task<StorefrontDto> EnsureForSellerAsync(Guid sellerUserId, string? preferredName = null)
    {
        if (sellerUserId == Guid.Empty)
            throw new ArgumentException("Invalid seller ID.", nameof(sellerUserId));

        var existing = (await _storefrontRepository.GetAllAsync())
            .FirstOrDefault(s => !s.IsDeleted && s.SellerUserId == sellerUserId);
        if (existing != null)
            return MapToDto(existing);

        var name = string.IsNullOrWhiteSpace(preferredName) ? "My Workshop" : preferredName.Trim();
        if (name.Length > MaxNameLength) name = name[..MaxNameLength];

        var storefront = new Storefront
        {
            SellerUserId = sellerUserId,
            NameAr = name,
            NameEn = name,
            DescriptionAr = string.Empty,
            DescriptionEn = string.Empty,
            Status = "Approved",
            AcceptsCustomRequests = false,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _storefrontRepository.Add(storefront);
        await _storefrontRepository.SaveAsync();
        return MapToDto(storefront);
    }

    // Update storefront
    public async Task UpdateAsync(
        UpdateStorefrontDto dto,
        Guid sellerUserId,
        string webRootPath)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.Id <= 0)
            throw new ArgumentOutOfRangeException(nameof(dto.Id));

        if (sellerUserId == Guid.Empty)
            throw new ArgumentException("Invalid seller ID.", nameof(sellerUserId));

        if (string.IsNullOrWhiteSpace(webRootPath))
            throw new ArgumentException("Web root path is required.", nameof(webRootPath));

        // Get storefront
        var storefront = await _storefrontRepository.GetByIdAsync(dto.Id);

        if (storefront == null || storefront.IsDeleted)
            throw new KeyNotFoundException("Storefront not found.");

        // Check ownership
        if (storefront.SellerUserId != sellerUserId)
            throw new UnauthorizedAccessException(
                "You are not authorized to update this storefront.");

        // Validate names
        var nameAr = dto.NameAr?.Trim();
        var nameEn = dto.NameEn?.Trim();

        if (string.IsNullOrWhiteSpace(nameAr))
            throw new ArgumentException("Arabic storefront name is required.");

        if (string.IsNullOrWhiteSpace(nameEn))
            throw new ArgumentException("English storefront name is required.");

        if (nameAr.Length > MaxNameLength || nameEn.Length > MaxNameLength)
            throw new ArgumentException(
                $"Storefront names cannot exceed {MaxNameLength} characters.");

        // Validate uploaded images before saving anything
        await ValidateImageAsync(dto.LogoFile);
        await ValidateImageAsync(dto.BannerFile);

        // Keep old image paths for cleanup after successful update
        var oldLogoPath = storefront.LogoPath;
        var oldBannerPath = storefront.BannerPath;

        var savedImagePaths = new List<string>();

        try
        {
            // Update basic information
            storefront.NameAr = nameAr;
            storefront.NameEn = nameEn;

            storefront.DescriptionAr = dto.DescriptionAr?.Trim();
            storefront.DescriptionEn = dto.DescriptionEn?.Trim();

            storefront.AcceptsCustomRequests = dto.AcceptsCustomRequests;

            // Upload new logo if provided
            if (dto.LogoFile != null)
            {
                var newLogoPath = await SaveImageAsync(
                    dto.LogoFile,
                    webRootPath);

                savedImagePaths.Add(newLogoPath);

                storefront.LogoPath = newLogoPath;
            }

            // Upload new banner if provided
            if (dto.BannerFile != null)
            {
                var newBannerPath = await SaveImageAsync(
                    dto.BannerFile,
                    webRootPath);

                savedImagePaths.Add(newBannerPath);

                storefront.BannerPath = newBannerPath;
            }

            // Save database changes
            _storefrontRepository.Update(storefront);

            await _storefrontRepository.SaveAsync();
        }
        catch
        {
            // Remove newly uploaded files if the update fails
            foreach (var imagePath in savedImagePaths)
            {
                TryDeleteImage(imagePath, webRootPath);
            }

            throw;
        }

        // Delete old images only after database update succeeds
        if (dto.LogoFile != null &&
            !string.Equals(oldLogoPath, storefront.LogoPath,
                StringComparison.OrdinalIgnoreCase))
        {
            TryDeleteImage(oldLogoPath, webRootPath);
        }

        if (dto.BannerFile != null &&
            !string.Equals(oldBannerPath, storefront.BannerPath,
                StringComparison.OrdinalIgnoreCase))
        {
            TryDeleteImage(oldBannerPath, webRootPath);
        }
    }

    // Validate image extension, size and file signature
    private static async Task ValidateImageAsync(IFormFile? file)
    {
        if (file == null)
            return;

        if (file.Length <= 0 || file.Length > MaxImageSizeBytes)
        {
            throw new ArgumentException(
                "Each image must be between 1 byte and 5 MB.");
        }

        var extension = Path.GetExtension(file.FileName);

        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException(
                "Only JPG, JPEG, PNG and WebP images are allowed.");
        }

        var header = new byte[12];

        await using var stream = file.OpenReadStream();

        var totalRead = 0;

        while (totalRead < header.Length)
        {
            var bytesRead = await stream.ReadAsync(
                header.AsMemory(totalRead, header.Length - totalRead));

            if (bytesRead == 0)
                break;

            totalRead += bytesRead;
        }

        var isJpeg =
            totalRead >= 3 &&
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF;

        var isPng =
            totalRead >= 8 &&
            header[0] == 0x89 &&
            header[1] == 0x50 &&
            header[2] == 0x4E &&
            header[3] == 0x47 &&
            header[4] == 0x0D &&
            header[5] == 0x0A &&
            header[6] == 0x1A &&
            header[7] == 0x0A;

        var isWebP =
            totalRead >= 12 &&
            header[0] == 0x52 &&
            header[1] == 0x49 &&
            header[2] == 0x46 &&
            header[3] == 0x46 &&
            header[8] == 0x57 &&
            header[9] == 0x45 &&
            header[10] == 0x42 &&
            header[11] == 0x50;

        var extensionMatchesContent =
            (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
             extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
                ? isJpeg
                : extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
                    ? isPng
                    : extension.Equals(".webp", StringComparison.OrdinalIgnoreCase)
                        ? isWebP
                        : false;

        if (!extensionMatchesContent)
        {
            throw new ArgumentException(
                "The uploaded file content does not match its extension.");
        }
    }

    // Save image to wwwroot/uploads/storefronts
    private static async Task<string> SaveImageAsync(
        IFormFile file,
        string webRootPath)
    {
        var folder = Path.Combine(
            webRootPath,
            "uploads",
            UploadFolderName);

        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        var fileName = $"{Guid.NewGuid()}{extension}";

        var fullPath = Path.Combine(folder, fileName);

        try
        {
            await using var stream = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await file.CopyToAsync(stream);
        }
        catch
        {
            TryDeletePhysicalFile(fullPath);
            throw;
        }

        return $"/uploads/{UploadFolderName}/{fileName}";
    }

    // Delete only images inside the storefront upload folder
    private static void TryDeleteImage(
        string? imagePath,
        string webRootPath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return;

        const string expectedPrefix = "/uploads/storefronts/";

        if (!imagePath.StartsWith(
                expectedPrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = imagePath[expectedPrefix.Length..];

        // Prevent directory traversal
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName != Path.GetFileName(fileName))
        {
            return;
        }

        var folder = Path.Combine(
            webRootPath,
            "uploads",
            UploadFolderName);

        var fullPath = Path.Combine(folder, fileName);

        TryDeletePhysicalFile(fullPath);
    }

    private static void TryDeletePhysicalFile(string fullPath)
    {
        try
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (IOException)
        {
            // Cleanup failure should not hide the original operation result.
        }
        catch (UnauthorizedAccessException)
        {
            // Cleanup failure should not hide the original operation result.
        }
    }

    // Map entity to DTO
    private static StorefrontDto MapToDto(Storefront s)
    {
        return new StorefrontDto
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
}
