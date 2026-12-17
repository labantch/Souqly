
using Souqly.Business.DTOs.Categories;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Business.Services.Catalog;

public class CategoryService : ICategoryService
{
    private readonly IGenericRepository<Category, int> _categoryRepository;

    public CategoryService(
        IGenericRepository<Category, int> categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    // Get All Categories
    public async Task<IEnumerable<CategoryDto>> GetAllAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();

        return categories
            .OrderBy(c => c.SortOrder)
            .Select(MapToDto)
            .ToList();
    }

    // Get Category By Id
    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        return category == null ? null : MapToDto(category);
    }

    // Create Category
    public async Task CreateAsync(CreateCategoryDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        ValidateNames(dto.NameAr, dto.NameEn);

        if (dto.ParentId.HasValue)
        {
            var parent = await _categoryRepository.GetByIdAsync(dto.ParentId.Value);

            if (parent == null)
                throw new KeyNotFoundException("Parent category not found.");

            if (!parent.IsActive && dto.IsActive)
                throw new InvalidOperationException(
                    "Cannot create an active category under an inactive parent.");
        }
        else
        {
            await EnsureRootNamesAreUniqueAsync(
                dto.NameAr, dto.NameEn, null);
        }

        var category = new Category
        {
            NameAr = dto.NameAr.Trim(),
            NameEn = dto.NameEn.Trim(),
            ParentId = dto.ParentId,
            ImagePath = dto.ImagePath,
            SortOrder = dto.SortOrder,
            IsActive = dto.IsActive
        };

        _categoryRepository.Add(category);

        await _categoryRepository.SaveAsync();
    }

    // Update Category
    public async Task UpdateAsync(UpdateCategoryDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        ValidateNames(dto.NameAr, dto.NameEn);

        var category = await _categoryRepository.GetByIdAsync(dto.Id);

        if (category == null)
            throw new KeyNotFoundException("Category not found.");

        if (dto.ParentId.HasValue)
        {
            var parent = await _categoryRepository.GetByIdAsync(dto.ParentId.Value);

            if (parent == null)
                throw new KeyNotFoundException("Parent category not found.");

            if (dto.ParentId.Value == dto.Id)
                throw new InvalidOperationException(
                    "A category cannot be its own parent.");

            if (await IsDescendantAsync(dto.ParentId.Value, dto.Id))
                throw new InvalidOperationException(
                    "A category cannot be moved under one of its descendants.");

            if (!parent.IsActive && dto.IsActive)
                throw new InvalidOperationException(
                    "Cannot activate a category under an inactive parent.");
        }

        if (dto.ParentId == null)
        {
            await EnsureRootNamesAreUniqueAsync(
                dto.NameAr, dto.NameEn, dto.Id);
        }

        category.NameAr = dto.NameAr.Trim();
        category.NameEn = dto.NameEn.Trim();
        category.ParentId = dto.ParentId;
        category.ImagePath = dto.ImagePath;
        category.SortOrder = dto.SortOrder;
        category.IsActive = dto.IsActive;

        _categoryRepository.Update(category);

        await _categoryRepository.SaveAsync();
    }

    // Deactivate Category
    public async Task DeactivateAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
            throw new KeyNotFoundException("Category not found.");

        var allCategories = await _categoryRepository.GetAllAsync();

        var hasActiveChildren = allCategories.Any(c =>
            c.ParentId == id && c.IsActive);

        if (hasActiveChildren)
            throw new InvalidOperationException(
                "Cannot deactivate a category that has active subcategories.");

        category.IsActive = false;

        _categoryRepository.Update(category);

        await _categoryRepository.SaveAsync();
    }

    // Validate Category Names
    private static void ValidateNames(string? nameAr, string? nameEn)
    {
        if (string.IsNullOrWhiteSpace(nameAr))
            throw new ArgumentException("Arabic category name is required.");

        if (string.IsNullOrWhiteSpace(nameEn))
            throw new ArgumentException("English category name is required.");
    }

    // Ensure Root Category Names Are Unique
    private async Task EnsureRootNamesAreUniqueAsync(
        string nameAr,
        string nameEn,
        int? excludedId)
    {
        var categories = await _categoryRepository.GetAllAsync();

        var duplicate = categories.Any(c =>
            c.ParentId == null &&
            c.Id != excludedId &&
            (
                string.Equals(c.NameAr.Trim(), nameAr.Trim(),
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.NameEn.Trim(), nameEn.Trim(),
                    StringComparison.OrdinalIgnoreCase)
            ));

        if (duplicate)
            throw new InvalidOperationException(
                "A root category with the same Arabic or English name already exists.");
    }

    // Check Whether a Category Is a Descendant
    private async Task<bool> IsDescendantAsync(
        int categoryId,
        int possibleAncestorId)
    {
        var categories = (await _categoryRepository.GetAllAsync()).ToList();

        var currentId = categoryId;

        while (true)
        {
            var current = categories.FirstOrDefault(c => c.Id == currentId);

            if (current == null || current.ParentId == null)
                return false;

            if (current.ParentId.Value == possibleAncestorId)
                return true;

            currentId = current.ParentId.Value;
        }
    }

    // Map Entity to DTO
    private static CategoryDto MapToDto(Category category)
    {
        return new CategoryDto
        {
            Id = category.Id,
            NameAr = category.NameAr,
            NameEn = category.NameEn,
            ParentId = category.ParentId,
            ImagePath = category.ImagePath,
            SortOrder = category.SortOrder,
            IsActive = category.IsActive
        };
    }
}
