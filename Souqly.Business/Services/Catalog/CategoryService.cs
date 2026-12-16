
using Souqly.Business.DTOs.Categories;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Business.Services.Catalog;

public class CategoryService : ICategoryService
{
    private readonly IGenericRepository<Category, int> _categoryRepository;

    // Constructor
    public CategoryService(
        IGenericRepository<Category, int> categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    // Get All Categories
    public async Task<IEnumerable<CategoryDto>> GetAllAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();

        return categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            NameAr = c.NameAr,
            NameEn = c.NameEn,
            ParentId = c.ParentId,
            ImagePath = c.ImagePath,
            SortOrder = c.SortOrder,
            IsActive = c.IsActive
        });
    }

    // Get Category By Id
    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
            return null;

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

    // Create Category
    public async Task CreateAsync(CreateCategoryDto dto)
    {
        var category = new Category
        {
            NameAr = dto.NameAr,
            NameEn = dto.NameEn,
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
        var category = await _categoryRepository.GetByIdAsync(dto.Id);

        if (category == null)
            throw new Exception("Category not found");

        category.NameAr = dto.NameAr;
        category.NameEn = dto.NameEn;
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
            throw new Exception("Category not found");

        category.IsActive = false;

        _categoryRepository.Update(category);

        await _categoryRepository.SaveAsync();
    }
}
