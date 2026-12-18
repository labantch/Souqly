using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Products;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers.Seller;

[Area("Seller")]

//[Authorize(Roles = "Seller")]
public class ProductsController : Controller
{
    private const string IndexView = "~/Views/Areas/Seller/Views/Products/Index.cshtml";
    private const string CreateView = "~/Views/Areas/Seller/Views/Products/Create.cshtml";
    private const string EditView = "~/Views/Areas/Seller/Views/Products/Edit.cshtml";

    private readonly IProductService _productService;
    private readonly IStorefrontService _storefrontService;
    private readonly ICategoryService _categoryService;
    private readonly IWebHostEnvironment _environment;

    public ProductsController(
        IProductService productService,
        IStorefrontService storefrontService,
        ICategoryService categoryService,
        IWebHostEnvironment environment)
    {
        _productService = productService;
        _storefrontService = storefrontService;
        _categoryService = categoryService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var storefront = await GetSellerStorefrontAsync();

        if (storefront == null)
        {
            TempData["ErrorMessage"] = "You do not have an active storefront yet.";
            return RedirectToAction("Manage", "Storefront");
        }

        var products = await _productService.GetByStorefrontAsync(storefront.Id);
        return View(IndexView, products);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var storefront = await GetSellerStorefrontAsync();

        if (storefront == null)
            return RedirectToAction("Manage", "Storefront");

        await LoadCategoriesAsync();

        return View(CreateView, new CreateProductDto
        {
            StorefrontId = storefront.Id,
            PrepDays = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProductDto dto)
    {
        var storefront = await GetSellerStorefrontAsync();

        if (storefront == null)
            return RedirectToAction("Manage", "Storefront");

        dto.StorefrontId = storefront.Id;

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View(CreateView, dto);
        }

        try
        {
            await _productService.CreateAsync(dto, _environment.WebRootPath);

            TempData["SuccessMessage"] = dto.SubmitForApproval
                ? "Product created and submitted for admin approval."
                : "Product saved as draft.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadCategoriesAsync();
            return View(CreateView, dto);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var storefront = await GetSellerStorefrontAsync();

        if (storefront == null)
            return RedirectToAction("Manage", "Storefront");

        var product = await _productService.GetByIdAsync(id);

        if (product == null || product.StorefrontId != storefront.Id)
            return NotFound();

        var dto = new UpdateProductDto
        {
            Id = product.Id,
            CategoryId = product.CategoryId,
            NameAr = product.NameAr,
            NameEn = product.NameEn,
            DescriptionAr = product.DescriptionAr,
            DescriptionEn = product.DescriptionEn,
            Price = product.Price,
            Stock = product.Stock,
            FulfillmentType = product.FulfillmentType,
            PrepDays = product.PrepDays,
            AcceptsCustomRequests = product.AcceptsCustomRequests,
            Attributes = product.Attributes
        };

        ViewBag.ExistingImages = product.ImagePaths;
        ViewBag.CurrentStatus = product.Status;
        ViewBag.RejectReason = product.RejectReason;

        await LoadCategoriesAsync();

        return View(EditView, dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UpdateProductDto dto)
    {
        var storefront = await GetSellerStorefrontAsync();

        if (storefront == null)
            return RedirectToAction("Manage", "Storefront");

        var existing = await _productService.GetByIdAsync(dto.Id);

        if (existing == null || existing.StorefrontId != storefront.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.ExistingImages = existing.ImagePaths;
            ViewBag.CurrentStatus = existing.Status;
            ViewBag.RejectReason = existing.RejectReason;

            await LoadCategoriesAsync();
            return View(EditView, dto);
        }

        try
        {
            await _productService.UpdateAsync(dto, _environment.WebRootPath);

            TempData["SuccessMessage"] = "Product updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            ViewBag.ExistingImages = existing.ImagePaths;
            ViewBag.CurrentStatus = existing.Status;
            ViewBag.RejectReason = existing.RejectReason;

            await LoadCategoriesAsync();

            return View(EditView, dto);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitForApproval(int id)
    {
        var storefront = await GetSellerStorefrontAsync();

        if (storefront == null)
            return RedirectToAction("Manage", "Storefront");

        try
        {
            await _productService.SubmitForApprovalAsync(id, storefront.Id);

            TempData["SuccessMessage"] = "Product submitted for approval.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<Business.DTOs.Storefronts.StorefrontDto?> GetSellerStorefrontAsync()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(idValue, out var userId))
            return null;

        return await _storefrontService.GetBySellerUserIdAsync(userId);
    }

    private async Task LoadCategoriesAsync()
    {
        var categories = await _categoryService.GetAllAsync();

        ViewBag.Categories = categories.Where(c => c.IsActive).ToList();
    }
}