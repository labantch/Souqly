using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Localization;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = AppRoles.Seller)]
[Route("seller/coverage")]
public class CoverageController(ISellerCoverageService coverage, IGovernorateService governorates) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["Coverage"] = await coverage.GetForSellerAsync(User.UserId());
        return View("~/Views/Areas/Seller/Views/Coverage/Index.cshtml", await governorates.GetActiveAsync());
    }

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int[] governorateIds)
    {
        try
        {
            await coverage.SaveAsync(User.UserId(), governorateIds);
            TempData["Success"] = L.T("Coverage saved.", "تم حفظ نطاق التوصيل.");
        }
        catch (IdentityRuleException ex) { TempData["Error"] = L.M(ex.Message); }
        return RedirectToAction(nameof(Index));
    }
}
