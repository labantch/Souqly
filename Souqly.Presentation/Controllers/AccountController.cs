using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Localization;
using Souqly.Presentation.Services;
using Souqly.Presentation.ViewModels.Account;

namespace Souqly.Presentation.Controllers;

public class AccountController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    IAccountEmailSender email,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    ICartService cartService) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        model.Email = model.Email.Trim();
        var user = await users.FindByEmailAsync(model.Email);
        if (user is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                await MergeGuestCartAsync(user.Id);
                return await RedirectAfterLoginAsync(user, model.ReturnUrl);
            }
            if (result.IsLockedOut)
                return Fail(model, L.T("Too many attempts. Try again in 15 minutes.", "محاولات كثيرة. حاول بعد ١٥ دقيقة."));
            // Explain why only to someone who knows the password.
            if (result.IsNotAllowed && await users.CheckPasswordAsync(user, model.Password))
                return Fail(model, user.IsSuspended
                    ? L.T("Your account is suspended. Contact support.", "حسابك موقوف. تواصل مع الدعم.")
                    : L.T("Confirm your email first.", "أكد بريدك الإلكتروني أولاً."));
        }
        return Fail(model, L.T("Wrong email or password.", "البريد أو كلمة المرور غير صحيحة."));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect("/");
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        model.Email = model.Email.Trim();
        model.FullName = model.FullName.Trim();
        model.Phone = model.Phone.Trim();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = model.Email, Email = model.Email,
            FullName = model.FullName, PhoneNumber = model.Phone
        };
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded) result = await users.AddToRoleAsync(user, AppRoles.Customer);
        if (!result.Succeeded) { AddErrors(result); return View(model); }

        var token = Encode(await users.GenerateEmailConfirmationTokenAsync(user));
        var link = Link(nameof(ConfirmEmail), new { userId = user.Id, code = token });
        await email.SendAsync(user.Email!, "Souqly: confirm your email | أكد بريدك", link);

        if (users.Options.SignIn.RequireConfirmedEmail)
            return Message(L.T("Check your email", "راجع بريدك"),
                L.T("Confirm your email, then sign in.", "أكد بريدك ثم سجل الدخول."), DevLink(link));

        await signIn.SignInAsync(user, isPersistent: false);
        await MergeGuestCartAsync(user.Id);
        return await RedirectAfterLoginAsync(user, model.ReturnUrl);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(Guid userId, string code)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        var ok = user is not null && Decode(code) is { } token && (await users.ConfirmEmailAsync(user, token)).Succeeded;
        return Message(ok ? L.T("Email confirmed", "تم تأكيد البريد") : L.T("Invalid link", "رابط غير صالح"),
            ok ? L.T("Your account is verified.", "تم التحقق من حسابك.") : L.T("This link is invalid or expired.", "الرابط غير صالح أو منتهي."));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        model.Email = model.Email.Trim();
        var user = await users.FindByEmailAsync(model.Email);
        string? devLink = null;
        if (user is not null)
        {
            var token = Encode(await users.GeneratePasswordResetTokenAsync(user));
            var link = Link(nameof(ResetPassword), new { email = user.Email, code = token });
            await email.SendAsync(user.Email!, "Souqly: reset your password | إعادة تعيين كلمة المرور", link);
            devLink = DevLink(link);
        }
        // Same answer whether or not the account exists.
        return Message(L.T("Check your email", "راجع بريدك"),
            L.T("If the account exists, a reset link was sent.", "إن كان الحساب موجوداً فقد أرسلنا رابط إعادة التعيين."), devLink);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string email, string code) => View(new ResetPasswordViewModel { Email = email, Code = code });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email);
        var token = Decode(model.Code);
        var result = user is null || token is null
            ? IdentityResult.Failed(users.ErrorDescriber.InvalidToken())
            : await users.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        return Message(L.T("Password changed", "تم تغيير كلمة المرور"), L.T("Sign in with your new password.", "سجل الدخول بكلمة المرور الجديدة."));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return LocalRedirect("/");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private async Task<IActionResult> RedirectAfterLoginAsync(ApplicationUser user, string? returnUrl)
    {
        // Hub staff are restricted to /hub, so a returnUrl elsewhere would only show 403.
        if (await users.IsInRoleAsync(user, AppRoles.HubStaff)) return LocalRedirect("/hub/inbox");
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        if (await users.IsInRoleAsync(user, AppRoles.Administrator)) return LocalRedirect("/admin/users");
        if (await users.IsInRoleAsync(user, AppRoles.DeliveryProvider)) return LocalRedirect("/delivery/profile");
        return LocalRedirect("/");
    }

    /// <summary>Moves the anonymous cookie basket into the signed-in user's cart.</summary>
    private async Task MergeGuestCartAsync(Guid userId)
    {
        var lines = GuestCart.Read(Request);

        foreach (var line in lines)
        {
            try
            {
                await cartService.AddToCartAsync(userId, line.ProductId, line.Quantity);
            }
            catch
            {
                // Product unavailable or not enough stock: skip that line, keep the rest.
            }
        }

        if (lines.Count > 0 || Request.Cookies.ContainsKey(GuestCart.CookieName))
            GuestCart.Clear(Request, Response);
    }

    private ViewResult Fail(object model, string error)
    {
        ModelState.AddModelError(string.Empty, error);
        return View(model);
    }

    private ViewResult Message(string title, string text, string? devLink = null)
    {
        ViewData["Title"] = title;
        ViewData["Text"] = text;
        ViewData["DevLink"] = devLink;
        return View("Message");
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors.DistinctBy(e => e.Description))
        {
            // Put field-specific errors next to the relevant input instead of the summary.
            var field = error.Code.StartsWith("Password", StringComparison.Ordinal)
                ? nameof(RegisterViewModel.Password)
                : error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)
                    ? nameof(RegisterViewModel.Email)
                    : string.Empty;
            ModelState.AddModelError(field, error.Description);
        }
    }

    // Set "App:PublicBaseUrl" in production so links never depend on the Host header.
    private string Link(string action, object values)
    {
        var baseUrl = configuration["App:PublicBaseUrl"] ?? $"{Request.Scheme}://{Request.Host}";
        return baseUrl.TrimEnd('/') + Url.Action(action, "Account", values);
    }

    private string? DevLink(string link) => environment.IsDevelopment() && !email.IsConfigured ? link : null;

    private static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? Decode(string code)
    {
        try { return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
        catch (FormatException) { return null; }
    }
}
