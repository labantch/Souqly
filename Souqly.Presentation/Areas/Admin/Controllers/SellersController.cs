using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Domain.Enums;
using Souqly.Presentation.Localization;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
[Route("admin/sellers")]
public class SellersController(ISellerApplicationService applications) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(SellerApplicationStatus status = SellerApplicationStatus.Pending)
    {
        ViewData["Status"] = status;
        return View("~/Views/Areas/Admin/Views/Sellers/Index.cshtml", await applications.GetByStatusAsync(status));
    }

    [HttpPost("{id:int}/decide"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, bool approve, string? reason)
    {
        try
        {
            if (reason?.Length > 500) reason = reason[..500];
            await applications.DecideAsync(User.UserId(), id, approve, reason);
            TempData["Success"] = L.T("Decision saved.", "تم حفظ القرار.");
        }
        catch (IdentityRuleException ex) { TempData["Error"] = L.M(ex.Message); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Index));
    }
}
