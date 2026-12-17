using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Localization;
using Souqly.Presentation.ViewModels.Account;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
[Route("admin/staff")]
public class CreateStaffController(IAccountAdminService accounts) : Controller
{
    [HttpGet("")]
    public Task<IActionResult> Index() => PageAsync(new CreateStaffViewModel { Role = AppRoles.HubStaff });

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStaffViewModel model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await accounts.CreateStaffAsync(User.UserId(), new CreateStaffDto(
                    model.Role, model.FullName, model.Email, model.Phone, model.Password, model.HubId));
                TempData["Success"] = L.T("Account created.", "تم إنشاء الحساب.");
                return RedirectToAction(nameof(Index));
            }
            catch (IdentityRuleException ex) { ModelState.AddModelError(string.Empty, L.M(ex.Message)); }
            catch (KeyNotFoundException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        return await PageAsync(model);
    }

    private async Task<IActionResult> PageAsync(CreateStaffViewModel model)
    {
        ViewData["Hubs"] = await accounts.GetActiveHubsAsync();
        return View("~/Views/Areas/Admin/Views/CreateStaff/Index.cshtml", model);
    }
}
