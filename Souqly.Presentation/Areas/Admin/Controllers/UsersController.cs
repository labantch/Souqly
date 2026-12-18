using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Localization;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
[Route("admin/users")]
public class UsersController(IAccountAdminService accounts) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, string? role, int page = 1)
    {
        ViewData["Query"] = q;
        ViewData["Role"] = role;
        return View("~/Views/Areas/Admin/Views/Users/Index.cshtml", await accounts.SearchAsync(q, role, page));
    }

    [HttpPost("{id:guid}/suspension"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspension(Guid id, bool suspend, string? reason)
    {
        try
        {
            await accounts.SetSuspendedAsync(User.UserId(), id, suspend, reason);
            TempData["Success"] = suspend ? L.T("Account suspended.", "تم إيقاف الحساب.") : L.T("Account reactivated.", "تم تفعيل الحساب.");
        }
        catch (IdentityRuleException ex) { TempData["Error"] = L.M(ex.Message); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Index));
    }
}
