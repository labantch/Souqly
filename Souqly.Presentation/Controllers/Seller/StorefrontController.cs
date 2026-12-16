using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Storefronts;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers.Seller;

[Authorize(Roles = "Seller")]
public class StorefrontController : Controller
{
    private readonly IStorefrontService _storefrontService;
    private readonly IWebHostEnvironment _environment;

    public StorefrontController(
        IStorefrontService storefrontService,
        IWebHostEnvironment environment)
    {
        _storefrontService = storefrontService;
        _environment = environment;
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
            ViewBag.ErrorMessage = "No storefront found for your account.";
            return View(new UpdateStorefrontDto());
        }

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

        ViewBag.StorefrontStatus = storefront.Status;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(UpdateStorefrontDto model)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Challenge();

        try
        {
            await _storefrontService.UpdateAsync(model, userId, _environment.WebRootPath);
            TempData["SuccessMessage"] = "Storefront updated successfully.";
            return RedirectToAction(nameof(Manage));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var current = await _storefrontService.GetBySellerUserIdAsync(userId);
            if (current != null)
            {
                model.LogoPath = current.LogoPath;
                model.BannerPath = current.BannerPath;
                ViewBag.StorefrontStatus = current.Status;
            }
            return View(model);
        }
    }

    private Guid GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idValue, out var guid) ? guid : Guid.Empty;
    }
}