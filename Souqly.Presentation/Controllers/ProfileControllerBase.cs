using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Presentation.Localization;
using Souqly.Presentation.ViewModels.Account;

namespace Souqly.Presentation.Controllers;

public abstract class ProfileControllerBase(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    private const string ProfileView = "~/Views/Account/Profile.cshtml";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await CurrentAsync();
        return View(ProfileView, new ProfileViewModel
        {
            FullName = user.FullName, Phone = user.PhoneNumber, Email = user.Email!, MemberSince = user.CreatedAt
        });
    }

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(ProfileViewModel model)
    {
        var user = await CurrentAsync();
        if (!ModelState.IsValid)
        {
            model.Email = user.Email!;
            model.MemberSince = user.CreatedAt;
            return View(ProfileView, model);
        }
        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.Phone?.Trim();
        var result = await users.UpdateAsync(user);
        Report(result, L.T("Profile saved.", "تم حفظ الملف."));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("password"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
            return RedirectToAction(nameof(Index));
        }
        var user = await CurrentAsync();
        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded) await signIn.RefreshSignInAsync(user);
        Report(result, L.T("Password changed.", "تم تغيير كلمة المرور."));
        return RedirectToAction(nameof(Index));
    }

    private void Report(IdentityResult result, string success)
    {
        if (result.Succeeded) TempData["Success"] = success;
        else TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
    }

    private async Task<ApplicationUser> CurrentAsync() =>
        await users.GetUserAsync(User) ?? throw new InvalidOperationException("Signed-in user not found.");
}
