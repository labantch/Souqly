using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Categories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Constants;

namespace Souqly.Presentation.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
[Route("admin/categories")]
public class CategoriesController : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Categories/Index.cshtml";
    private const string CreateView = "~/Views/Areas/Admin/Views/Categories/Create.cshtml";
    private const string EditView = "~/Views/Areas/Admin/Views/Categories/Edit.cshtml";

    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var categories = await _categoryService.GetAllAsync();
        return View(IndexView, categories);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create()
    {
        await LoadParentsAsync();
        return View(CreateView, new CreateCategoryDto());
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadParentsAsync();
            return View(CreateView, dto);
        }

        await _categoryService.CreateAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("edit/{id:int}")]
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
        return View(EditView, dto);
    }

    [HttpPost("edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadParentsAsync(dto.Id);
            return View(EditView, dto);
        }

        await _categoryService.UpdateAsync(dto);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("deactivate/{id:int}")]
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
