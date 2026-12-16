
using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Catalog;
using Souqly.Business.Interfaces.Repositories;
using Souqly.DataAccess.Data;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Repositories;

public class CatalogDiscoveryRepository : ICatalogDiscoveryRepository
{
    private readonly SouqlyDbContext _context;

    public CatalogDiscoveryRepository(SouqlyDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultDto<ProductCardDto>> SearchProductsAsync(ProductFilterDto filter)
    {
        int page = filter.Page < 1 ? 1 : filter.Page;
        int pageSize = filter.PageSize is < 1 or > 60 ? 12 : filter.PageSize;

        var query = _context.Products
            .AsNoTracking()
            .Where(p => !p.IsDeleted
                        && !p.IsHidden
                        && p.Status == ProductStatus.Approved
                        && !p.Storefront.IsDeleted
                        && p.Storefront.Status == "Approved"
                        && p.Category.IsActive);

        string? keyword = filter.Keyword?.Trim().ToLower();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(p =>
                (p.NameAr != null && p.NameAr.ToLower().Contains(keyword)) ||
                (p.NameEn != null && p.NameEn.ToLower().Contains(keyword)) ||
                (p.DescriptionAr != null && p.DescriptionAr.ToLower().Contains(keyword)) ||
                (p.DescriptionEn != null && p.DescriptionEn.ToLower().Contains(keyword)));
        }

        if (filter.CategoryId.HasValue)
        {
            int catId = filter.CategoryId.Value;

            query = query.Where(p =>
                p.CategoryId == catId ||
                p.Category.ParentId == catId);
        }

        if (filter.MinPrice.HasValue)
            query = query.Where(p => p.Price >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= filter.MaxPrice.Value);

        if (filter.FulfillmentType.HasValue)
            query = query.Where(p => p.FulfillmentType == filter.FulfillmentType.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.OrderByDescending(p =>
                    (p.NameAr != null && p.NameAr.ToLower().Contains(keyword) ? 2 : 0) +
                    (p.NameEn != null && p.NameEn.ToLower().Contains(keyword) ? 2 : 0) +
                    (p.DescriptionAr != null && p.DescriptionAr.ToLower().Contains(keyword) ? 1 : 0) +
                    (p.DescriptionEn != null && p.DescriptionEn.ToLower().Contains(keyword) ? 1 : 0))
                .ThenByDescending(p => p.CreatedAt);
        }
        else
        {
            query = filter.SortBy?.ToLower() switch
            {
                "price_asc" => query.OrderBy(p => p.Price),
                "price_desc" => query.OrderByDescending(p => p.Price),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };
        }

        int totalCount = await query.CountAsync();

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductCardDto
            {
                Id = p.Id,
                StorefrontId = p.StorefrontId,
                StorefrontNameAr = p.Storefront.NameAr,
                StorefrontNameEn = p.Storefront.NameEn,
                CategoryId = p.CategoryId,
                NameAr = p.NameAr,
                NameEn = p.NameEn,
                Price = p.Price,
                Stock = p.Stock,
                FulfillmentType = p.FulfillmentType,
                PrepDays = p.PrepDays,

                MainImagePath = p.ProductImages
                    .OrderByDescending(i => i.IsMain)
                    .ThenBy(i => i.SortOrder)
                    .Select(i => i.Path)
                    .FirstOrDefault(),

                ReviewsCount = p.Reviews.Count(r => !r.IsHidden),

                AverageRating = p.Reviews.Any(r => !r.IsHidden)
                    ? p.Reviews.Where(r => !r.IsHidden)
                        .Average(r => (double)r.Rating)
                    : 0
            })
            .ToListAsync();

        return new PagedResultDto<ProductCardDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PublicProductDetailsDto?> GetPublicProductDetailsAsync(int productId)
    {
        var p = await _context.Products
            .AsNoTracking()
            .Include(x => x.Storefront)
            .Include(x => x.Category)
            .Include(x => x.ProductImages)
            .Include(x => x.ProductAttributes)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x =>
                x.Id == productId
                && !x.IsDeleted
                && !x.IsHidden
                && x.Status == ProductStatus.Approved
                && !x.Storefront.IsDeleted
                && x.Storefront.Status == "Approved"
                && x.Category.IsActive);

        if (p == null)
            return null;

        var visibleReviews = p.Reviews
            .Where(r => !r.IsHidden)
            .ToList();

        return new PublicProductDetailsDto
        {
            Id = p.Id,
            StorefrontId = p.StorefrontId,
            StorefrontNameAr = p.Storefront.NameAr,
            StorefrontNameEn = p.Storefront.NameEn,
            StorefrontAcceptsCustomRequests = p.Storefront.AcceptsCustomRequests,
            CategoryId = p.CategoryId,
            CategoryNameAr = p.Category.NameAr,
            CategoryNameEn = p.Category.NameEn,
            NameAr = p.NameAr,
            NameEn = p.NameEn,
            DescriptionAr = p.DescriptionAr,
            DescriptionEn = p.DescriptionEn,
            Price = p.Price,
            Stock = p.Stock,
            FulfillmentType = p.FulfillmentType,
            PrepDays = p.PrepDays,
            AcceptsCustomRequests = p.AcceptsCustomRequests,

            ImagePaths = p.ProductImages
                .OrderByDescending(i => i.IsMain)
                .ThenBy(i => i.SortOrder)
                .Select(i => i.Path)
                .ToList(),

            Attributes = p.ProductAttributes
                .Select(a => (a.Name, a.Value))
                .ToList(),

            ReviewsCount = visibleReviews.Count,

            AverageRating = visibleReviews.Count > 0
                ? visibleReviews.Average(r => (double)r.Rating)
                : 0
        };
    }

    public async Task<PagedResultDto<ProductCardDto>> GetStorefrontProductsAsync(
        int storefrontId,
        int page = 1,
        int pageSize = 12)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 60 ? 12 : pageSize;

        var query = _context.Products
            .AsNoTracking()
            .Where(p =>
                p.StorefrontId == storefrontId
                && !p.IsDeleted
                && !p.IsHidden
                && p.Status == ProductStatus.Approved
                && !p.Storefront.IsDeleted
                && p.Storefront.Status == "Approved"
                && p.Category.IsActive);

        int totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductCardDto
            {
                Id = p.Id,
                StorefrontId = p.StorefrontId,
                StorefrontNameAr = p.Storefront.NameAr,
                StorefrontNameEn = p.Storefront.NameEn,
                CategoryId = p.CategoryId,
                NameAr = p.NameAr,
                NameEn = p.NameEn,
                Price = p.Price,
                Stock = p.Stock,
                FulfillmentType = p.FulfillmentType,
                PrepDays = p.PrepDays,

                MainImagePath = p.ProductImages
                    .OrderByDescending(i => i.IsMain)
                    .ThenBy(i => i.SortOrder)
                    .Select(i => i.Path)
                    .FirstOrDefault(),

                ReviewsCount = p.Reviews.Count(r => !r.IsHidden),

                AverageRating = p.Reviews.Any(r => !r.IsHidden)
                    ? p.Reviews.Where(r => !r.IsHidden)
                        .Average(r => (double)r.Rating)
                    : 0
            })
            .ToListAsync();

        return new PagedResultDto<ProductCardDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
