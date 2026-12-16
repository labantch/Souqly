using Microsoft.AspNetCore.Http;
using Souqly.Business.DTOs.Products;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Catalog;

public class ProductService : IProductService
{
    private const int MaxImagesPerProduct = 5;
    private const long MaxImageSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly IGenericRepository<Product, int> _productRepository;
    private readonly IGenericRepository<ProductImage, int> _imageRepository;
    private readonly IGenericRepository<ProductAttribute, int> _attributeRepository;

    public ProductService(
        IGenericRepository<Product, int> productRepository,
        IGenericRepository<ProductImage, int> imageRepository,
        IGenericRepository<ProductAttribute, int> attributeRepository)
    {
        _productRepository = productRepository;
        _imageRepository = imageRepository;
        _attributeRepository = attributeRepository;
    }

    public async Task<IEnumerable<ProductDto>> GetByStorefrontAsync(int storefrontId)
    {
        var products = await _productRepository.GetAllAsync();

        return products
            .Where(p => !p.IsDeleted && p.StorefrontId == storefrontId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(MapToDto);
    }

    public async Task<IEnumerable<ProductDto>> GetPendingApprovalAsync()
    {
        var products = await _productRepository.GetAllAsync();

        return products
            .Where(p => !p.IsDeleted && p.Status == ProductStatus.PendingApproval)
            .OrderBy(p => p.CreatedAt)
            .Select(MapToDto);
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null || product.IsDeleted)
            return null;

        return MapToDto(product);
    }

    public async Task<int> CreateAsync(CreateProductDto dto, string webRootPath)
    {
        if (dto.Price <= 0)
            throw new Exception("Price must be greater than zero.");

        if (dto.Stock < 0)
            throw new Exception("Stock cannot be negative.");

        ValidateProductRules(
            dto.NameAr,
            dto.NameEn,
            dto.FulfillmentType,
            dto.PrepDays,
            newImageCount: dto.Images?.Count ?? 0,
            existingImageCount: 0,
            removedImageCount: 0,
            isSubmitting: dto.SubmitForApproval);

        ValidateFiles(dto.Images);

        var product = new Product
        {
            StorefrontId = dto.StorefrontId,
            CategoryId = dto.CategoryId,
            NameAr = dto.NameAr?.Trim(),
            NameEn = dto.NameEn?.Trim(),
            DescriptionAr = dto.DescriptionAr?.Trim(),
            DescriptionEn = dto.DescriptionEn?.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            FulfillmentType = dto.FulfillmentType,
            PrepDays = dto.PrepDays,
            AcceptsCustomRequests = dto.AcceptsCustomRequests,
            Status = dto.SubmitForApproval ? ProductStatus.PendingApproval : ProductStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        foreach (var attr in dto.Attributes.Where(a => !string.IsNullOrWhiteSpace(a.Name)))
        {
            product.ProductAttributes.Add(new ProductAttribute
            {
                Name = attr.Name.Trim(),
                Value = attr.Value.Trim()
            });
        }

        if (dto.Images is { Count: > 0 })
        {
            for (int i = 0; i < dto.Images.Count; i++)
            {
                var savedPath = await SaveImageAsync(dto.Images[i], webRootPath);
                product.ProductImages.Add(new ProductImage
                {
                    Path = savedPath,
                    IsMain = i == 0,
                    SortOrder = i + 1
                });
            }
        }

        _productRepository.Add(product);
        await _productRepository.SaveAsync();

        return product.Id;
    }

    public async Task UpdateAsync(UpdateProductDto dto, string webRootPath)
    {
        var product = await _productRepository.GetByIdAsync(dto.Id);

        if (product == null || product.IsDeleted)
            throw new Exception("Product not found.");

        if (dto.Price <= 0)
            throw new Exception("Price must be greater than zero.");

        if (dto.Stock < 0)
            throw new Exception("Stock cannot be negative.");

        int existingCount = product.ProductImages.Count;
        int removedCount = dto.RemovedImageIds.Count;
        int addedCount = dto.NewImages?.Count ?? 0;

        bool isSubmitting = dto.SubmitForApproval || product.Status == ProductStatus.PendingApproval;

        ValidateProductRules(
            dto.NameAr,
            dto.NameEn,
            dto.FulfillmentType,
            dto.PrepDays,
            newImageCount: addedCount,
            existingImageCount: existingCount,
            removedImageCount: removedCount,
            isSubmitting: isSubmitting);

        ValidateFiles(dto.NewImages);

        bool materialChange =
            product.FulfillmentType != dto.FulfillmentType ||
            product.PrepDays != dto.PrepDays ||
            product.Price != dto.Price ||
            product.CategoryId != dto.CategoryId ||
            product.NameAr != dto.NameAr?.Trim() ||
            product.NameEn != dto.NameEn?.Trim() ||
            addedCount > 0 ||
            removedCount > 0;

        product.CategoryId = dto.CategoryId;
        product.NameAr = dto.NameAr?.Trim();
        product.NameEn = dto.NameEn?.Trim();
        product.DescriptionAr = dto.DescriptionAr?.Trim();
        product.DescriptionEn = dto.DescriptionEn?.Trim();
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.FulfillmentType = dto.FulfillmentType;
        product.PrepDays = dto.PrepDays;
        product.AcceptsCustomRequests = dto.AcceptsCustomRequests;

        foreach (var oldAttr in product.ProductAttributes.ToList())
            _attributeRepository.Delete(oldAttr);

        product.ProductAttributes.Clear();
        foreach (var attr in dto.Attributes.Where(a => !string.IsNullOrWhiteSpace(a.Name)))
        {
            product.ProductAttributes.Add(new ProductAttribute
            {
                Name = attr.Name.Trim(),
                Value = attr.Value.Trim()
            });
        }

        if (removedCount > 0)
        {
            var toRemove = product.ProductImages
                .Where(img => dto.RemovedImageIds.Contains(img.Id))
                .ToList();

            foreach (var img in toRemove)
            {
                product.ProductImages.Remove(img);
                _imageRepository.Delete(img);
            }
        }

        if (dto.NewImages is { Count: > 0 })
        {
            int nextOrder = product.ProductImages.Count;
            foreach (var file in dto.NewImages)
            {
                nextOrder++;
                var savedPath = await SaveImageAsync(file, webRootPath);
                product.ProductImages.Add(new ProductImage
                {
                    Path = savedPath,
                    IsMain = product.ProductImages.Count == 0,
                    SortOrder = nextOrder
                });
            }
        }

        if (product.Status == ProductStatus.Approved && materialChange)
        {
            product.Status = ProductStatus.PendingApproval;
            product.RejectReason = null;
        }
        else if (dto.SubmitForApproval && product.Status is ProductStatus.Draft or ProductStatus.Rejected)
        {
            product.Status = ProductStatus.PendingApproval;
            product.RejectReason = null;
        }

        _productRepository.Update(product);
        await _productRepository.SaveAsync();
    }

    public async Task SubmitForApprovalAsync(int productId, int storefrontId)
    {
        var product = await _productRepository.GetByIdAsync(productId);

        if (product == null || product.IsDeleted || product.StorefrontId != storefrontId)
            throw new Exception("Product not found.");

        ValidateProductRules(
            product.NameAr,
            product.NameEn,
            product.FulfillmentType,
            product.PrepDays,
            newImageCount: 0,
            existingImageCount: product.ProductImages.Count,
            removedImageCount: 0,
            isSubmitting: true);

        product.Status = ProductStatus.PendingApproval;
        product.RejectReason = null;

        _productRepository.Update(product);
        await _productRepository.SaveAsync();
    }

    public async Task ApproveAsync(int productId, Guid adminId)
    {
        var product = await _productRepository.GetByIdAsync(productId);

        if (product == null || product.IsDeleted)
            throw new Exception("Product not found.");

        product.Status = ProductStatus.Approved;
        product.RejectReason = null;
        product.IsHidden = false;
        product.ReviewedByAdminId = adminId;
        product.ReviewedAt = DateTime.UtcNow;

        _productRepository.Update(product);
        await _productRepository.SaveAsync();
    }

    public async Task RejectAsync(int productId, Guid adminId, string rejectReason)
    {
        if (string.IsNullOrWhiteSpace(rejectReason))
            throw new Exception("Rejection reason is required.");

        var product = await _productRepository.GetByIdAsync(productId);

        if (product == null || product.IsDeleted)
            throw new Exception("Product not found.");

        product.Status = ProductStatus.Rejected;
        product.RejectReason = rejectReason.Trim();
        product.ReviewedByAdminId = adminId;
        product.ReviewedAt = DateTime.UtcNow;

        _productRepository.Update(product);
        await _productRepository.SaveAsync();
    }

    public async Task SetHiddenAsync(int productId, Guid adminId, bool isHidden)
    {
        var product = await _productRepository.GetByIdAsync(productId);

        if (product == null || product.IsDeleted)
            throw new Exception("Product not found.");

        product.IsHidden = isHidden;
        product.Status = isHidden ? ProductStatus.Hidden : ProductStatus.Approved;
        product.ReviewedByAdminId = adminId;
        product.ReviewedAt = DateTime.UtcNow;

        _productRepository.Update(product);
        await _productRepository.SaveAsync();
    }

    private static void ValidateProductRules(
        string? nameAr,
        string? nameEn,
        FulfillmentType fulfillmentType,
        int prepDays,
        int newImageCount,
        int existingImageCount,
        int removedImageCount,
        bool isSubmitting)
    {
        if (isSubmitting && string.IsNullOrWhiteSpace(nameAr) && string.IsNullOrWhiteSpace(nameEn))
            throw new Exception("At least one product name (Arabic or English) is required.");

        int finalImageCount = existingImageCount - removedImageCount + newImageCount;
        if (finalImageCount < 0 || finalImageCount > MaxImagesPerProduct)
            throw new Exception($"A product can have at most {MaxImagesPerProduct} images.");

        if (fulfillmentType == FulfillmentType.ReadyMade && (prepDays < 1 || prepDays > 3))
            throw new Exception("ReadyMade preparation days must be between 1 and 3.");

        if (fulfillmentType == FulfillmentType.MadeToOrder && (prepDays < 1 || prepDays > 30))
            throw new Exception("MadeToOrder preparation days must be between 1 and 30.");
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
        var folder = Path.Combine(webRootPath, "uploads", "products");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/products/{fileName}";
    }

    private static ProductDto MapToDto(Product p) => new()
    {
        Id = p.Id,
        StorefrontId = p.StorefrontId,
        CategoryId = p.CategoryId,
        NameAr = p.NameAr,
        NameEn = p.NameEn,
        DescriptionAr = p.DescriptionAr,
        DescriptionEn = p.DescriptionEn,
        Price = p.Price,
        Stock = p.Stock,
        Status = p.Status,
        FulfillmentType = p.FulfillmentType,
        PrepDays = p.PrepDays,
        AcceptsCustomRequests = p.AcceptsCustomRequests,
        RejectReason = p.RejectReason,
        IsHidden = p.IsHidden,
        ImagePaths = p.ProductImages.OrderBy(i => i.SortOrder).Select(i => i.Path).ToList(),
        Attributes = p.ProductAttributes.Select(a => new ProductAttributeInputDto { Name = a.Name, Value = a.Value }).ToList()
    };
}