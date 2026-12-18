
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Storefronts;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers.Seller;

[Area("Seller")]
[Authorize(Roles = "Seller")]
public class StorefrontController : Controller
{
    private readonly IStorefrontService _storefrontService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<StorefrontController> _logger;

    public StorefrontController(
        IStorefrontService storefrontService,
        IWebHostEnvironment environment,
        ILogger<StorefrontController> logger)
    {
        _storefrontService = storefrontService;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Manage()
    {
        var userId = GetCurrentUserId();

        if (userId == Guid.Empty)
            return Challenge();

        var storefront = await _storefrontService.GetBySellerUserIdAsync(userId);

        if (storefront == null)
        {
            storefront = await _storefrontService.EnsureForSellerAsync(userId);
            TempData["SuccessMessage"] =
                "Your workshop was created. Complete your store details below.";
        }

        ViewBag.StorefrontStatus = storefront.Status;

        var model = new UpdateStorefrontDto
        {
            Id = storefront.Id,
            NameAr = storefront.NameAr,
            NameEn = storefront.NameEn,
            DescriptionAr = storefront.DescriptionAr,
            DescriptionEn = storefront.DescriptionEn,
            LogoPath = storefront.LogoPath,
            BannerPath = storefront.BannerPath,
            AcceptsCustomRequests = storefront.AcceptsCustomRequests
        };

        return View("~/Views/Areas/Seller/Views/Storefront/Manage.cshtml", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(UpdateStorefrontDto model)
    {
        var userId = GetCurrentUserId();

        if (userId == Guid.Empty)
            return Challenge();

        // Check model validation before updating.
        if (!ModelState.IsValid)
        {
            await LoadCurrentStorefrontInfoAsync(model, userId);
            return View("~/Views/Areas/Seller/Views/Storefront/Manage.cshtml", model);
        }

        try
        {
            await _storefrontService.UpdateAsync(
                model,
                userId,
                _environment.WebRootPath);

            TempData["SuccessMessage"] =
                "Storefront updated successfully.";

            return RedirectToAction(nameof(Manage));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "An error occurred while updating storefront {StorefrontId}.",
                model.Id);

            ModelState.AddModelError(
                string.Empty,
                "An unexpected error occurred while updating your storefront. Please try again.");
        }

        await LoadCurrentStorefrontInfoAsync(model, userId);

        return View("~/Views/Areas/Seller/Views/Storefront/Manage.cshtml", model);
    }

    private async Task LoadCurrentStorefrontInfoAsync(
        UpdateStorefrontDto model,
        Guid userId)
    {
        var current = await _storefrontService.GetBySellerUserIdAsync(userId);

        if (current == null)
        {
            ViewBag.ErrorMessage =
                "No storefront found for your account.";

            return;
        }

        model.LogoPath = current.LogoPath;
        model.BannerPath = current.BannerPath;

        ViewBag.StorefrontStatus = current.Status;
    }

    private Guid GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(idValue, out var guid)
            ? guid
            : Guid.Empty;
    }
}
