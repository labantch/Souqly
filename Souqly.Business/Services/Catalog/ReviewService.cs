
using Microsoft.AspNetCore.Http;
using Souqly.Business.DTOs.Reviews;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Business.Services.Catalog;

public class ReviewService : IReviewService
{
    private const int MaxImagesPerReview = 5;
    private const long MaxImageSizeBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

    private readonly IReviewRepository _reviewCustomRepository;
    private readonly IGenericRepository<Review, int> _reviewRepository;

    public ReviewService(
        IReviewRepository reviewCustomRepository,
        IGenericRepository<Review, int> reviewRepository)
    {
        _reviewCustomRepository = reviewCustomRepository;
        _reviewRepository = reviewRepository;
    }

    public Task<IEnumerable<ReviewDto>> GetProductReviewsAsync(
        int productId,
        bool includeHidden = false)
    {
        return _reviewCustomRepository.GetProductReviewsAsync(
            productId, includeHidden);
    }

    public Task<IEnumerable<ReviewDto>> GetAllReviewsAsync(bool? isHidden = null)
    {
        return _reviewCustomRepository.GetAllReviewsAsync(isHidden);
    }

    public async Task<int> CreateAsync(
        CreateReviewDto dto,
        string webRootPath)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(webRootPath))
            throw new ArgumentException(
                "Web root path is required.", nameof(webRootPath));

        if (dto.Rating is < 1 or > 5)
            throw new ArgumentOutOfRangeException(
                nameof(dto.Rating), "Rating must be between 1 and 5.");

        if (dto.Images is { Count: > MaxImagesPerReview })
            throw new ArgumentException(
                $"A review can have at most {MaxImagesPerReview} images.");

        await ValidateFilesAsync(dto.Images);

        // التحقق من أهلية العميل والطلب والمنتج
        var isEligibleOrder =
            await _reviewCustomRepository.IsEligibleOrderAsync(
                dto.SellerOrderId, dto.UserId, dto.ProductId);

        if (!isEligibleOrder)
            throw new InvalidOperationException(
                "You can only review a product from a completed order.");

        // منع تكرار التقييم لنفس المنتج في نفس الطلب
        var alreadyReviewed =
            await _reviewCustomRepository.HasAlreadyReviewedAsync(
                dto.ProductId, dto.UserId, dto.SellerOrderId);

        if (alreadyReviewed)
            throw new InvalidOperationException(
                "You have already submitted a review for this product in this order.");

        var review = new Review
        {
            ProductId = dto.ProductId,
            UserId = dto.UserId,
            SellerOrderId = dto.SellerOrderId,
            Rating = dto.Rating,
            Comment = dto.Comment?.Trim(),
            IsHidden = false,
            CreatedAt = DateTime.UtcNow
        };

        var savedImagePaths = new List<string>();

        try
        {
            if (dto.Images is { Count: > 0 })
            {
                for (int i = 0; i < dto.Images.Count; i++)
                {
                    var savedPath = await SaveImageAsync(
                        dto.Images[i], webRootPath);

                    savedImagePaths.Add(savedPath);

                    review.ReviewImages.Add(new ReviewImage
                    {
                        Path = savedPath,
                        SortOrder = i + 1,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            _reviewRepository.Add(review);
            await _reviewRepository.SaveAsync();

            return review.Id;
        }
        catch
        {
            // حذف الصور لو فشل حفظ التقييم أو إحدى الصور
            DeleteSavedImages(webRootPath, savedImagePaths);
            throw;
        }
    }

    public async Task SetHiddenAsync(int reviewId, bool isHidden)
    {
        var review = await _reviewRepository.GetByIdAsync(reviewId);

        if (review == null)
            throw new KeyNotFoundException("Review not found.");

        review.IsHidden = isHidden;

        _reviewRepository.Update(review);
        await _reviewRepository.SaveAsync();
    }

    private static async Task ValidateFilesAsync(
        IEnumerable<IFormFile>? files)
    {
        if (files == null)
            return;

        foreach (var file in files)
        {
            if (file.Length == 0 || file.Length > MaxImageSizeBytes)
                throw new ArgumentException(
                    "Each image must be between 1 byte and 5 MB.");

            var extension = Path.GetExtension(file.FileName);

            if (!AllowedExtensions.Contains(extension))
                throw new ArgumentException(
                    "Only JPG, PNG, and WebP images are allowed.");

            // التحقق من محتوى الملف وليس الامتداد فقط
            var header = new byte[12];

            await using var stream = file.OpenReadStream();

            var totalRead = 0;

            while (totalRead < header.Length)
            {
                var read = await stream.ReadAsync(
                    header.AsMemory(totalRead));

                if (read == 0)
                    break;

                totalRead += read;
            }

            if (!IsValidImageContent(header, totalRead, extension))
                throw new ArgumentException(
                    "The uploaded file is not a valid image.");
        }
    }

    private static bool IsValidImageContent(
        byte[] header,
        int length,
        string extension)
    {
        if (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            return length >= 3 &&
                   header[0] == 0xFF &&
                   header[1] == 0xD8 &&
                   header[2] == 0xFF;
        }

        if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            return length >= 8 &&
                   header[0] == 0x89 &&
                   header[1] == 0x50 &&
                   header[2] == 0x4E &&
                   header[3] == 0x47 &&
                   header[4] == 0x0D &&
                   header[5] == 0x0A &&
                   header[6] == 0x1A &&
                   header[7] == 0x0A;
        }

        if (extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
        {
            return length >= 12 &&
                   header[0] == (byte)'R' &&
                   header[1] == (byte)'I' &&
                   header[2] == (byte)'F' &&
                   header[3] == (byte)'F' &&
                   header[8] == (byte)'W' &&
                   header[9] == (byte)'E' &&
                   header[10] == (byte)'B' &&
                   header[11] == (byte)'P';
        }

        return false;
    }

    private static async Task<string> SaveImageAsync(
        IFormFile file,
        string webRootPath)
    {
        var folder = Path.Combine(
            webRootPath, "uploads", "reviews");

        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        var fileCreated = false;

        try
        {
            await using var stream = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            fileCreated = true;

            await file.CopyToAsync(stream);
        }
        catch
        {
            if (fileCreated && File.Exists(fullPath))
                File.Delete(fullPath);

            throw;
        }

        return $"/uploads/reviews/{fileName}";
    }

    private static void DeleteSavedImages(
        string webRootPath,
        IEnumerable<string> savedImagePaths)
    {
        foreach (var imagePath in savedImagePaths)
        {
            try
            {
                var relativePath = imagePath.TrimStart('/')
                    .Replace('/', Path.DirectorySeparatorChar);

                var fullPath = Path.Combine(
                    webRootPath, relativePath);

                if (File.Exists(fullPath))
                    File.Delete(fullPath);
            }
            catch (IOException)
            {
                // لا نخفي الخطأ الأصلي بسبب فشل حذف ملف
            }
            catch (UnauthorizedAccessException)
            {
                // لا نخفي الخطأ الأصلي بسبب صلاحيات الملفات
            }
        }
    }
}
