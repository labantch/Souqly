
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

    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<IEnumerable<ProductDto>> GetByStorefrontAsync(int storefrontId)
    {
        var products = await _productRepository.GetByStorefrontWithDetailsAsync(storefrontId);

        return products.Select(MapToDto).ToList();
    }

    public async Task<IEnumerable<ProductDto>> GetPendingApprovalAsync()
    {
        var products = await _productRepository.GetPendingApprovalWithDetailsAsync();

        return products.Select(MapToDto).ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(id);

        return product == null ? null : MapToDto(product);
    }

    public async Task<int> CreateAsync(CreateProductDto dto, string webRootPath)
    {
        ValidatePriceAndStock(dto.Price, dto.Stock);

        ValidateProductRules(
            dto.NameAr,
            dto.NameEn,
            dto.FulfillmentType,
            dto.PrepDays,
            dto.Images?.Count ?? 0,
            0,
            true);

        ValidateFiles(dto.Images);
        ValidateAttributes(dto.Attributes);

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
            Status = dto.SubmitForApproval
                ? ProductStatus.PendingApproval
                : ProductStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        foreach (var attr in dto.Attributes)
        {
            product.ProductAttributes.Add(new ProductAttribute
            {
                Name = attr.Name.Trim(),
                Value = attr.Value.Trim()
            });
        }

        var savedPaths = new List<string>();

        try
        {
            if (dto.Images != null)
            {
                for (int i = 0; i < dto.Images.Count; i++)
                {
                    var path = await SaveImageAsync(dto.Images[i], webRootPath);
                    savedPaths.Add(path);

                    product.ProductImages.Add(new ProductImage
                    {
                        Path = path,
                        IsMain = i == 0,
                        SortOrder = i + 1
                    });
                }
            }

            _productRepository.Add(product);
            await _productRepository.SaveAsync();

            return product.Id;
        }
        catch
        {
            DeletePhysicalImages(savedPaths, webRootPath);
            throw;
        }
    }

    public async Task UpdateAsync(UpdateProductDto dto, string webRootPath)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(dto.Id);

        if (product == null)
            throw new Exception("Product not found.");

        ValidatePriceAndStock(dto.Price, dto.Stock);

        var removedIds = dto.RemovedImageIds ?? new List<int>();

        if (removedIds.Distinct().Count() != removedIds.Count)
            throw new Exception("Duplicate image IDs were provided.");

        var imagesToRemove = product.ProductImages
            .Where(img => removedIds.Contains(img.Id))
            .ToList();

        if (imagesToRemove.Count != removedIds.Count)
            throw new Exception("One or more images do not belong to this product.");

        int addedCount = dto.NewImages?.Count ?? 0;
        int finalImageCount = product.ProductImages.Count - imagesToRemove.Count + addedCount;

        bool isSubmitting = dto.SubmitForApproval ||
                            product.Status == ProductStatus.PendingApproval;

        ValidateProductRules(
            dto.NameAr,
            dto.NameEn,
            dto.FulfillmentType,
            dto.PrepDays,
            addedCount,
            finalImageCount - addedCount,
            isSubmitting);

        ValidateFiles(dto.NewImages);
        ValidateAttributes(dto.Attributes);

        bool materialChange =
            product.FulfillmentType != dto.FulfillmentType ||
            product.PrepDays != dto.PrepDays ||
            product.Price != dto.Price ||
            product.CategoryId != dto.CategoryId ||
            product.NameAr != dto.NameAr?.Trim() ||
            product.NameEn != dto.NameEn?.Trim() ||
            product.DescriptionAr != dto.DescriptionAr?.Trim() ||
            product.DescriptionEn != dto.DescriptionEn?.Trim() ||
            product.AcceptsCustomRequests != dto.AcceptsCustomRequests ||
            addedCount > 0 ||
            imagesToRemove.Count > 0 ||
            AttributesChanged(product.ProductAttributes, dto.Attributes);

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
            product.ProductAttributes.Remove(oldAttr);

        foreach (var attr in dto.Attributes)
        {
            product.ProductAttributes.Add(new ProductAttribute
            {
                Name = attr.Name.Trim(),
                Value = attr.Value.Trim()
            });
        }

        var oldImagePaths = imagesToRemove.Select(img => img.Path).ToList();

        foreach (var img in imagesToRemove)
            product.ProductImages.Remove(img);

        // Ensure one remaining image is the main image.
        foreach (var img in product.ProductImages)
            img.IsMain = false;

        var firstRemainingImage = product.ProductImages
            .OrderBy(img => img.SortOrder)
            .FirstOrDefault();

        if (firstRemainingImage != null)
            firstRemainingImage.IsMain = true;

        var newPaths = new List<string>();

        try
        {
            if (dto.NewImages != null)
            {
                int nextOrder = product.ProductImages.Count;

                foreach (var file in dto.NewImages)
                {
                    var path = await SaveImageAsync(file, webRootPath);
                    newPaths.Add(path);

                    nextOrder++;

                    product.ProductImages.Add(new ProductImage
                    {
                        Path = path,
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
            else if (dto.SubmitForApproval &&
                     product.Status is ProductStatus.Draft or ProductStatus.Rejected)
            {
                product.Status = ProductStatus.PendingApproval;
                product.RejectReason = null;
            }

            await _productRepository.SaveAsync();

            // Delete physical files only after database save succeeds.
            DeletePhysicalImages(oldImagePaths, webRootPath);
        }
        catch
        {
            DeletePhysicalImages(newPaths, webRootPath);
            throw;
        }
    }

    public async Task SubmitForApprovalAsync(int productId, int storefrontId)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(productId);

        if (product == null || product.StorefrontId != storefrontId)
            throw new Exception("Product not found.");

        if (product.Status != ProductStatus.Draft &&
            product.Status != ProductStatus.Rejected)
        {
            throw new Exception("Only Draft or Rejected products can be submitted.");
        }

        ValidateProductRules(
            product.NameAr,
            product.NameEn,
            product.FulfillmentType,
            product.PrepDays,
            0,
            product.ProductImages.Count,
            true);

        product.Status = ProductStatus.PendingApproval;
        product.RejectReason = null;

        await _productRepository.SaveAsync();
    }

    public async Task ApproveAsync(int productId, Guid adminId)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(productId);

        if (product == null)
            throw new Exception("Product not found.");

        if (product.Status != ProductStatus.PendingApproval)
            throw new Exception("Only pending products can be approved.");

        product.Status = ProductStatus.Approved;
        product.RejectReason = null;
        product.IsHidden = false;
        product.ReviewedByAdminId = adminId;
        product.ReviewedAt = DateTime.UtcNow;

        await _productRepository.SaveAsync();
    }

    public async Task RejectAsync(int productId, Guid adminId, string rejectReason)
    {
        if (string.IsNullOrWhiteSpace(rejectReason))
            throw new Exception("Rejection reason is required.");

        if (rejectReason.Trim().Length > 500)
            throw new Exception("Rejection reason cannot exceed 500 characters.");

        var product = await _productRepository.GetByIdWithDetailsAsync(productId);

        if (product == null)
            throw new Exception("Product not found.");

        if (product.Status != ProductStatus.PendingApproval)
            throw new Exception("Only pending products can be rejected.");

        product.Status = ProductStatus.Rejected;
        product.RejectReason = rejectReason.Trim();
        product.ReviewedByAdminId = adminId;
        product.ReviewedAt = DateTime.UtcNow;

        await _productRepository.SaveAsync();
    }

    public async Task SetHiddenAsync(int productId, Guid adminId, bool isHidden)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(productId);

        if (product == null)
            throw new Exception("Product not found.");

        if (isHidden && product.Status != ProductStatus.Approved)
            throw new Exception("Only approved products can be hidden.");

        if (!isHidden && product.Status != ProductStatus.Hidden)
            throw new Exception("Only hidden products can be unhidden.");

        product.IsHidden = isHidden;
        product.Status = isHidden
            ? ProductStatus.Hidden
            : ProductStatus.Approved;

        product.ReviewedByAdminId = adminId;
        product.ReviewedAt = DateTime.UtcNow;

        await _productRepository.SaveAsync();
    }

    private static void ValidatePriceAndStock(decimal price, int stock)
    {
        if (price <= 0)
            throw new Exception("Price must be greater than zero.");

        if (stock < 0)
            throw new Exception("Stock cannot be negative.");
    }

    private static void ValidateProductRules(
        string? nameAr,
        string? nameEn,
        FulfillmentType fulfillmentType,
        int prepDays,
        int newImageCount,
        int existingImageCount,
        bool isSubmitting)
    {
        if (isSubmitting &&
            string.IsNullOrWhiteSpace(nameAr) &&
            string.IsNullOrWhiteSpace(nameEn))
        {
            throw new Exception("At least one product name is required.");
        }

        int finalImageCount = existingImageCount + newImageCount;

        if (finalImageCount > MaxImagesPerProduct)
            throw new Exception($"A product can have at most {MaxImagesPerProduct} images.");

        if (fulfillmentType == FulfillmentType.ReadyMade &&
            (prepDays < 1 || prepDays > 3))
        {
            throw new Exception("ReadyMade preparation days must be between 1 and 3.");
        }

        if (fulfillmentType == FulfillmentType.MadeToOrder &&
            (prepDays < 1 || prepDays > 30))
        {
            throw new Exception("MadeToOrder preparation days must be between 1 and 30.");
        }
    }

    private static void ValidateFiles(IEnumerable<IFormFile>? files)
    {
        if (files == null)
            return;

        foreach (var file in files)
        {
            if (file.Length == 0 || file.Length > MaxImageSizeBytes)
                throw new Exception("Each image must be between 1 byte and 5 MB.");

            var extension = Path.GetExtension(file.FileName);

            if (!AllowedExtensions.Contains(extension))
                throw new Exception("Only JPG, PNG, and WebP images are allowed.");
        }
    }

    private static void ValidateAttributes(List<ProductAttributeInputDto>? attributes)
    {
        if (attributes == null)
            return;

        foreach (var attr in attributes)
        {
            if (string.IsNullOrWhiteSpace(attr.Name) ||
                string.IsNullOrWhiteSpace(attr.Value))
            {
                throw new Exception("Attribute name and value are required.");
            }

            if (attr.Name.Trim().Length > 100)
                throw new Exception("Attribute name cannot exceed 100 characters.");

            if (attr.Value.Trim().Length > 200)
                throw new Exception("Attribute value cannot exceed 200 characters.");
        }
    }

    private static bool AttributesChanged(
        IEnumerable<ProductAttribute> current,
        List<ProductAttributeInputDto> updated)
    {
        var oldAttributes = current
            .Select(a => $"{a.Name.Trim()}|{a.Value.Trim()}")
            .OrderBy(x => x)
            .ToList();

        var newAttributes = updated
            .Select(a => $"{a.Name.Trim()}|{a.Value.Trim()}")
            .OrderBy(x => x)
            .ToList();

        return !oldAttributes.SequenceEqual(newAttributes);
    }

    private static async Task<string> SaveImageAsync(
        IFormFile file,
        string webRootPath)
    {
        if (string.IsNullOrWhiteSpace(webRootPath))
            throw new Exception("Web root path is not configured.");

        var folder = Path.Combine(webRootPath, "uploads", "products");
        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew);
        await file.CopyToAsync(stream);

        return $"/uploads/products/{fileName}";
    }

    private static void DeletePhysicalImages(
        IEnumerable<string> paths,
        string webRootPath)
    {
        foreach (var path in paths)
        {
            var relativePath = path.TrimStart('/')
                .Replace('/', Path.DirectorySeparatorChar);

            var fullPath = Path.Combine(webRootPath, relativePath);

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
    }

    private static ProductDto MapToDto(Product p)
    {
        return new ProductDto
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
            ImagePaths = p.ProductImages
                .OrderBy(i => i.SortOrder)
                .Select(i => i.Path)
                .ToList(),
            Images = p.ProductImages
                .OrderBy(i => i.SortOrder)
                .Select(i => new ProductImageDto { Id = i.Id, Path = i.Path })
                .ToList(),
            Attributes = p.ProductAttributes
                .Select(a => new ProductAttributeInputDto
                {
                    Name = a.Name,
                    Value = a.Value
                })
                .ToList()
        };
    }
}
