using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Localization;
using Souqly.Presentation.ViewModels.Account;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize]
[Route("seller/onboarding")]
public class OnboardingController(ISellerApplicationService applications) : Controller
{
    private const string ApplyView = "~/Views/Areas/Seller/Views/Onboarding/Apply.cshtml";

    [HttpGet(""), HttpGet("apply")]
    public Task<IActionResult> Apply() => PageAsync(new SellerApplyViewModel());

    [HttpPost("apply"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply([Bind(Prefix = "Form")] SellerApplyViewModel form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await applications.SubmitAsync(User.UserId(), form.BusinessName, form.Description, form.Phone);
                TempData["Success"] = L.T("Application submitted.", "تم إرسال الطلب.");
                return RedirectToAction(nameof(Apply));
            }
            catch (IdentityRuleException ex) { ModelState.AddModelError(string.Empty, L.M(ex.Message)); }
        }
        return await PageAsync(form);
    }

    private async Task<IActionResult> PageAsync(SellerApplyViewModel form) => View(ApplyView, new SellerApplyPageViewModel
    {
        Form = form,
        Latest = await applications.GetLatestForUserAsync(User.UserId()),
        IsSeller = User.IsInRole(AppRoles.Seller)
    });
}
