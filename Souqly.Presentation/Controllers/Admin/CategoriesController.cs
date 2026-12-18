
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
    private readonly IWebHostEnvironment _env;

    public CategoriesController(ICategoryService categoryService, IWebHostEnvironment env)
    {
        _categoryService = categoryService;
        _env = env;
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
    public async Task<IActionResult> Create(CreateCategoryDto dto, IFormFile? imageFile)
    {
        if (!ModelState.IsValid)
        {
            await LoadParentsAsync();
            return View(CreateView, dto);
        }

        try
        {
            if (imageFile is { Length: > 0 })
                dto.ImagePath = await SaveImageAsync(imageFile);

            await _categoryService.CreateAsync(dto);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is InvalidOperationException
                                      or ArgumentException
                                      or KeyNotFoundException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadParentsAsync();
            return View(CreateView, dto);
        }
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
    public async Task<IActionResult> Edit(UpdateCategoryDto dto, IFormFile? imageFile)
    {
        if (!ModelState.IsValid)
        {
            await LoadParentsAsync(dto.Id);
            return View(EditView, dto);
        }

        try
        {
            if (imageFile is { Length: > 0 })
                dto.ImagePath = await SaveImageAsync(imageFile);

            await _categoryService.UpdateAsync(dto);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is InvalidOperationException
                                      or ArgumentException
                                      or KeyNotFoundException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadParentsAsync(dto.Id);
            return View(EditView, dto);
        }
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

    private async Task<string> SaveImageAsync(IFormFile file)
    {
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowed.Contains(ext))
            throw new ArgumentException("Only JPG, PNG, or WEBP images are allowed.");

        if (file.Length > 2 * 1024 * 1024)
            throw new ArgumentException("Image must be 2 MB or smaller.");

        var folder = Path.Combine(_env.WebRootPath, "images", "categories");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/images/categories/{fileName}";
    }
}
