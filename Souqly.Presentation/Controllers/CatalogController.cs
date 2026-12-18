
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Catalog;
using Souqly.Business.DTOs.Reviews;
using Souqly.Business.DTOs.Storefronts;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers;

public class CatalogController : Controller
{
    private readonly ICatalogDiscoveryService _catalogDiscoveryService;
    private readonly ICategoryService _categoryService;
    private readonly IStorefrontService _storefrontService;
    private readonly IReviewService _reviewService;
    private readonly IWebHostEnvironment _environment;

    public CatalogController(
        ICatalogDiscoveryService catalogDiscoveryService,
        ICategoryService categoryService,
        IStorefrontService storefrontService,
        IReviewService reviewService,
        IWebHostEnvironment environment)
    {
        _catalogDiscoveryService = catalogDiscoveryService;
        _categoryService = categoryService;
        _storefrontService = storefrontService;
        _reviewService = reviewService;
        _environment = environment;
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
    public async Task<IActionResult> Category(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);

        if (category == null || !category.IsActive)
            return NotFound();

        var filter = new ProductFilterDto
        {
            CategoryId = id,
            Page = 1,
            PageSize = 12
        };

        var products = await _catalogDiscoveryService.SearchProductsAsync(filter);

        var isArabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        ViewData["CategoryName"] = isArabic && !string.IsNullOrWhiteSpace(category.NameAr)
            ? category.NameAr
            : category.NameEn;

        return View("~/Views/Shop/Category.cshtml", products);
    }

    [HttpGet]
    public async Task<IActionResult> ProductDetails(int id)
    {
        var product = await _catalogDiscoveryService.GetPublicProductDetailsAsync(id);

        if (product == null)
            return NotFound();

        ViewBag.Reviews = await _reviewService.GetProductReviewsAsync(
            id,
            includeHidden: false
        );

        return View("~/Views/Product/Details.cshtml", product);
    }

    [HttpGet]
    public async Task<IActionResult> Storefront(int id, int page = 1)
    {
        var storefront = await _storefrontService.GetByIdAsync(id);

        if (storefront == null || storefront.Status != "Approved")
            return NotFound();

        var products = await _catalogDiscoveryService.GetStorefrontProductsAsync(
            id,
            page,
            12
        );

        // The public storefront view expects a PublicStorefrontDto (not the paged product list).
        var model = new PublicStorefrontDto
        {
            Id = storefront.Id,
            NameAr = storefront.NameAr,
            NameEn = storefront.NameEn,
            DescriptionAr = storefront.DescriptionAr,
            DescriptionEn = storefront.DescriptionEn,
            LogoPath = storefront.LogoPath,
            BannerPath = storefront.BannerPath,
            AcceptsCustomRequests = storefront.AcceptsCustomRequests,
            Products = products.Items.ToList()
        };

        ViewBag.Storefront = storefront;
        ViewBag.Page = products.Page;
        ViewBag.TotalPages = products.TotalPages;

        return View("~/Views/Storefront/Index.cshtml", model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(CreateReviewDto dto)
    {
        var userId = GetCurrentUserId();

        if (userId == Guid.Empty)
            return Challenge();

        dto.UserId = userId;

        try
        {
            await _reviewService.CreateAsync(dto, _environment.WebRootPath);
            TempData["SuccessMessage"] = "Review submitted successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(ProductDetails), new { id = dto.ProductId });
    }

    private Guid GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(idValue, out var guid)
            ? guid
            : Guid.Empty;
    }
}
