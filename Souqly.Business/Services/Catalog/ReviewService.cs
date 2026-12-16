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
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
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

    public Task<IEnumerable<ReviewDto>> GetProductReviewsAsync(int productId, bool includeHidden = false)
    {
        return _reviewCustomRepository.GetProductReviewsAsync(productId, includeHidden);
    }

    public async Task<int> CreateAsync(CreateReviewDto dto, string webRootPath)
    {
        if (dto.Rating is < 1 or > 5)
            throw new Exception("Rating must be between 1 and 5.");

        if (dto.Images is { Count: > MaxImagesPerReview })
            throw new Exception($"A review can have at most {MaxImagesPerReview} images.");

        ValidateFiles(dto.Images);

        // التحقق من أن الطلب يخص المستخدم، وحالته Completed، ويحتوي على هذا المنتج
        var isEligibleOrder = await _reviewCustomRepository.IsEligibleOrderAsync(dto.SellerOrderId, dto.UserId, dto.ProductId);

        if (!isEligibleOrder)
            throw new Exception("You can only review a product from a completed order.");

        // منع تكرار التقييم لنفس المنتج في نفس الطلب
        var alreadyReviewed = await _reviewCustomRepository.HasAlreadyReviewedAsync(dto.ProductId, dto.UserId, dto.SellerOrderId);

        if (alreadyReviewed)
            throw new Exception("You have already submitted a review for this product in this order.");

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

        if (dto.Images is { Count: > 0 })
        {
            for (int i = 0; i < dto.Images.Count; i++)
            {
                var savedPath = await SaveImageAsync(dto.Images[i], webRootPath);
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

    public async Task SetHiddenAsync(int reviewId, bool isHidden)
    {
        var review = await _reviewRepository.GetByIdAsync(reviewId);

        if (review == null)
            throw new Exception("Review not found.");

        review.IsHidden = isHidden;

        _reviewRepository.Update(review);
        await _reviewRepository.SaveAsync();
    }

    private static void ValidateFiles(IEnumerable<IFormFile>? files)
    {
        if (files == null) return;

        foreach (var file in files)
        {
            if (file.Length == 0 || file.Length > MaxImageSizeBytes)
                throw new Exception($"Each image must be between 1 byte and {MaxImageSizeBytes / (1024 * 1024)} MB.");

            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext))
                throw new Exception("Only JPG, PNG, and WebP images are allowed.");
        }
    }

    private static async Task<string> SaveImageAsync(IFormFile file, string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "uploads", "reviews");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/reviews/{fileName}";
    }
}