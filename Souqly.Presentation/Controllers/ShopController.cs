using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Catalog;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers;

/// <summary>
/// Public shop routes. The marketplace views link to "Shop" while the discovery
/// logic lives in <see cref="CatalogController"/>; this controller forwards the
/// shop entry points so existing links continue to resolve.
/// </summary>
public class ShopController : Controller
{
    private readonly ICatalogDiscoveryService _catalogDiscoveryService;
    private readonly ICategoryService _categoryService;

    public ShopController(
        ICatalogDiscoveryService catalogDiscoveryService,
        ICategoryService categoryService)
    {
        _catalogDiscoveryService = catalogDiscoveryService;
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(ProductFilterDto filter)
    {
        var result = await _catalogDiscoveryService.SearchProductsAsync(filter);
        var categories = await _categoryService.GetAllAsync();

        ViewBag.Categories = categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ToList();
        ViewBag.Filter = filter;

        return View("~/Views/Shop/Index.cshtml", result);
    }

    [HttpGet]
    public async Task<IActionResult> Category(int? id)
    {
        if (id is null or <= 0)
        {
            // Without a category id, show the shop listing with the category filter UI.
            var categories = await _categoryService.GetAllAsync();
            ViewBag.Categories = categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ToList();

            var filter = new ProductFilterDto { Page = 1, PageSize = 12 };
            ViewBag.Filter = filter;
            var all = await _catalogDiscoveryService.SearchProductsAsync(filter);
            return View("~/Views/Shop/Index.cshtml", all);
        }

        var category = await _categoryService.GetByIdAsync(id.Value);
        if (category == null || !category.IsActive)
            return NotFound();

        var products = await _catalogDiscoveryService.SearchProductsAsync(new ProductFilterDto
        {
            CategoryId = id.Value,
            Page = 1,
            PageSize = 12
        });

        var isArabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        ViewData["CategoryName"] = isArabic && !string.IsNullOrWhiteSpace(category.NameAr)
            ? category.NameAr
            : category.NameEn;

        return View("~/Views/Shop/Category.cshtml", products);
    }

    [HttpGet]
    public IActionResult ProductDetails(int id) =>
        RedirectToAction("ProductDetails", "Catalog", new { id });
}
