using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace Souqly.Presentation.Localization;

public static class L
{
    public static bool IsAr => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
    public static string T(string en, string ar) => IsAr ? ar : en;

    /// <summary>Picks a side of an "English|Arabic" message; other strings pass through.</summary>
    public static string M(string message)
    {
        var parts = message.Split('|');
        return parts.Length == 2 ? parts[IsAr ? 1 : 0].Trim() : message;
    }

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : throw new InvalidOperationException("Signed-in user has no id.");
}

// Lets DataAnnotations error messages be written as "English|Arabic".
public sealed class PipeStringLocalizer : IStringLocalizer
{
    public LocalizedString this[string name] => new(name, L.M(name));
    public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(L.M(name), arguments));
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}

public sealed class BilingualIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError E(string code, string en, string ar) => new() { Code = code, Description = L.T(en, ar) };

    public override IdentityError DuplicateEmail(string email) => E(nameof(DuplicateEmail), "This email is already registered.", "هذا البريد مسجل بالفعل.");
    public override IdentityError DuplicateUserName(string userName) => E(nameof(DuplicateUserName), "This email is already registered.", "هذا البريد مسجل بالفعل.");
    public override IdentityError PasswordTooShort(int length) => E(nameof(PasswordTooShort), $"Password needs at least {length} characters.", $"كلمة المرور {length} أحرف على الأقل.");
    public override IdentityError PasswordRequiresDigit() => E(nameof(PasswordRequiresDigit), "Password needs a number.", "كلمة المرور تحتاج رقماً.");
    public override IdentityError PasswordRequiresLower() => E(nameof(PasswordRequiresLower), "Password needs a lowercase letter.", "كلمة المرور تحتاج حرفاً صغيراً.");
    public override IdentityError PasswordRequiresUpper() => E(nameof(PasswordRequiresUpper), "Password needs an uppercase letter.", "كلمة المرور تحتاج حرفاً كبيراً.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => E(nameof(PasswordRequiresNonAlphanumeric), "Password needs a special character.", "كلمة المرور تحتاج رمزاً خاصاً.");
    public override IdentityError PasswordMismatch() => E(nameof(PasswordMismatch), "Current password is wrong.", "كلمة المرور الحالية غير صحيحة.");
    public override IdentityError InvalidToken() => E(nameof(InvalidToken), "This link is invalid or expired.", "الرابط غير صالح أو منتهي.");
}
