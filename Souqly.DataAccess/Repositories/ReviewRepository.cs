using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Reviews;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly SouqlyDbContext _context;

    public ReviewRepository(SouqlyDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ReviewDto>> GetAllReviewsAsync(bool? isHidden = null)
    {
        var query = _context.Reviews.AsNoTracking().AsQueryable();

        if (isHidden.HasValue)
            query = query.Where(r => r.IsHidden == isHidden.Value);

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                ProductId = r.ProductId,
                UserId = r.UserId,
                SellerOrderId = r.SellerOrderId,
                Rating = r.Rating,
                Comment = r.Comment,
                IsHidden = r.IsHidden,
                CreatedAt = r.CreatedAt,
                ImagePaths = r.ReviewImages
                    .OrderBy(i => i.SortOrder)
                    .Select(i => i.Path)
                    .ToList()
            })
            .ToListAsync();
    }
    public async Task<IEnumerable<ReviewDto>> GetProductReviewsAsync(int productId, bool includeHidden = false)
    {
        var query = _context.Reviews
            .AsNoTracking()
            .Include(r => r.ReviewImages)
            .Where(r => r.ProductId == productId);

        if (!includeHidden)
            query = query.Where(r => !r.IsHidden);

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return reviews.Select(MapToDto);
    }

    public Task<bool> IsEligibleOrderAsync(int sellerOrderId, Guid userId, int productId)
    {
        return _context.SellerOrders
            .AsNoTracking()
            .AnyAsync(so => so.Id == sellerOrderId
                            && so.Status == SellerOrderStatus.Completed
                            && so.ParentOrder.CustomerId == userId
                            && so.OrderItems.Any(oi => oi.ProductId == productId));
    }

    public Task<bool> HasAlreadyReviewedAsync(int productId, Guid userId, int sellerOrderId)
    {
        return _context.Reviews
            .AsNoTracking()
            .AnyAsync(r => r.UserId == userId
                           && r.ProductId == productId
                           && r.SellerOrderId == sellerOrderId);
    }

    private static ReviewDto MapToDto(Review r) => new()
    {
        Id = r.Id,
        ProductId = r.ProductId,
        UserId = r.UserId,
        SellerOrderId = r.SellerOrderId,
        Rating = r.Rating,
        Comment = r.Comment,
        IsHidden = r.IsHidden,
        CreatedAt = r.CreatedAt,
        ImagePaths = r.ReviewImages.OrderBy(i => i.SortOrder).Select(i => i.Path).ToList()
    };
}