using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Localization;
using Souqly.Presentation.ViewModels.Account;

namespace Souqly.Presentation.Controllers;

public abstract class ProfileControllerBase(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    private const string ProfileView = "~/Views/Account/Profile.cshtml";

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(ProfileView, await PageAsync());

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([Bind(Prefix = "Profile")] ProfileViewModel model)
    {
        var user = await CurrentAsync();
        if (!ModelState.IsValid) return View(ProfileView, await PageAsync(null, model));

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        var result = await users.UpdateAsync(user);
        if (result.Succeeded)
        {
            TempData["Success"] = L.T("Profile saved.", "تم حفظ الملف.");
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors) ModelState.AddModelError("", L.M(error.Description));
        return View(ProfileView, await PageAsync(null, model));
    }

    [HttpPost("password"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Password([Bind(Prefix = "Password")] ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(ProfileView, await PageAsync(model));

        var user = await CurrentAsync();
        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded)
        {
            await signIn.RefreshSignInAsync(user);
            TempData["Success"] = L.T("Password changed.", "تم تغيير كلمة المرور.");
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("Password.CurrentPassword",
            L.T("Current password is wrong.", "كلمة المرور الحالية غير صحيحة."));
        return View(ProfileView, await PageAsync(new ChangePasswordViewModel()));
    }

    private async Task<ProfilePageViewModel> PageAsync(
        ChangePasswordViewModel? password = null, ProfileViewModel? submitted = null)
    {
        var user = await CurrentAsync();
        var profile = submitted ?? new ProfileViewModel
        {
            FullName = user.FullName,
            Phone = user.PhoneNumber,
            Email = user.Email ?? "",
            MemberSince = user.CreatedAt,
            Role = RoleOf(),
            EmailConfirmed = user.EmailConfirmed,
            ProfileImagePath = user.ProfileImagePath
        };

        return new ProfilePageViewModel { Profile = profile, Password = password ?? new ChangePasswordViewModel() };
    }

    private string RoleOf() =>
        User.IsInRole(AppRoles.Administrator) ? AppRoles.Administrator :
        User.IsInRole(AppRoles.Seller) ? AppRoles.Seller :
        User.IsInRole(AppRoles.HubStaff) ? AppRoles.HubStaff :
        User.IsInRole(AppRoles.DeliveryProvider) ? AppRoles.DeliveryProvider :
        AppRoles.Customer;

    private async Task<ApplicationUser> CurrentAsync() =>
        await users.GetUserAsync(User) ?? throw new InvalidOperationException("Signed-in user not found.");
}
