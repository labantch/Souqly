
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Categories;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers.Admin;


[Authorize(Roles = "Administrator")]
public class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _categoryService.GetAllAsync();
        return View(categories);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadParentsAsync();
        return View(new CreateCategoryDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadParentsAsync();
            return View(dto);
        }

        await _categoryService.CreateAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);

        if (category == null)
            return NotFound();

        var dto = new UpdateCategoryDto
        {
            Id = category.Id,
            NameAr = category.NameAr,
            NameEn = category.NameEn,
            ParentId = category.ParentId,
            ImagePath = category.ImagePath,
            SortOrder = category.SortOrder,
            IsActive = category.IsActive
        };

        await LoadParentsAsync(id);
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadParentsAsync(dto.Id);
            return View(dto);
        }

        await _categoryService.UpdateAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        await _categoryService.DeactivateAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadParentsAsync(int? excludeId = null)
    {
        var categories = await _categoryService.GetAllAsync();

        ViewBag.Parents = categories
            .Where(c => c.ParentId == null && c.Id != excludeId && c.IsActive)
            .ToList();
    }
}
