
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Categories;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Presentation.Controllers;

public class CategoriesController : Controller
{
    private readonly IGenericRepository<Category, int> _categoryRepository;

    public CategoriesController(
        IGenericRepository<Category, int> categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _categoryRepository.GetAllAsync();

        var categoryDtos = categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            NameAr = c.NameAr,
            NameEn = c.NameEn,
            ParentId = c.ParentId,
            ImagePath = c.ImagePath,
            SortOrder = c.SortOrder,
            IsActive = c.IsActive
        });

        return View(categoryDtos);
    }
}
