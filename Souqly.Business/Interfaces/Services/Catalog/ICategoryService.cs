
using Souqly.Business.DTOs.Categories;

namespace Souqly.Business.Interfaces.Services.Catalog;

public interface ICategoryService
{
    Task<IEnumerable<CategoryDto>> GetAllAsync();

    Task<CategoryDto?> GetByIdAsync(int id);

    Task CreateAsync(CreateCategoryDto dto);

    Task UpdateAsync(UpdateCategoryDto dto);

    Task DeactivateAsync(int id);
}
