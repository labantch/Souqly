using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Souqly.Business.DTOs.Identity;

namespace Souqly.Presentation.ViewModels.Account;

internal static class Msg
{
    public const string Required = "This field is required.|هذا الحقل مطلوب.";
    public const string Email = "Enter a valid email.|أدخل بريداً صحيحاً.";
    public const string Phone = "Enter a valid Egyptian mobile (01XXXXXXXXX or +20...).|أدخل رقم محمول مصري صحيح.";
    public const string TooLong = "This text is too long.|النص أطول من المسموح.";
    public const string Confirm = "Passwords do not match.|كلمتا المرور غير متطابقتين.";
    public const string PhonePattern = @"^(\+20|0)1[0125]\d{8}$";
    public const string Password = "At least 8 characters, including a letter and a special character.|٨ أحرف على الأقل، بما في ذلك حرف ورمز خاص.";
    public const string PasswordPattern = @"^(?=.*[A-Za-z])(?=.*[^A-Za-z0-9]).{8,}$";
}

public sealed class LoginViewModel
{
    [Required(ErrorMessage = Msg.Required), EmailAddress(ErrorMessage = Msg.Email)] public string Email { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = Msg.Required), StringLength(150, ErrorMessage = Msg.TooLong)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), EmailAddress(ErrorMessage = Msg.Email), StringLength(256, ErrorMessage = Msg.TooLong)] public string Email { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), RegularExpression(Msg.PhonePattern, ErrorMessage = Msg.Phone)] public string Phone { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), RegularExpression(Msg.PasswordPattern, ErrorMessage = Msg.Password), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = Msg.Confirm)] public string ConfirmPassword { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessage = Msg.Required), EmailAddress(ErrorMessage = Msg.Email)] public string Email { get; set; } = "";
}

public sealed class ResetPasswordViewModel
{
    [Required(ErrorMessage = Msg.Required), EmailAddress(ErrorMessage = Msg.Email)] public string Email { get; set; } = "";
    [Required(ErrorMessage = Msg.Required)] public string Code { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), RegularExpression(Msg.PasswordPattern, ErrorMessage = Msg.Password), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = Msg.Confirm)] public string ConfirmPassword { get; set; } = "";
}

public sealed class ProfileViewModel
{
    [Required(ErrorMessage = Msg.Required), StringLength(150, ErrorMessage = Msg.TooLong)] public string FullName { get; set; } = "";
    [RegularExpression(Msg.PhonePattern, ErrorMessage = Msg.Phone)] public string? Phone { get; set; }
    public string Email { get; set; } = "";
    public DateTime MemberSince { get; set; }
    public string Role { get; set; } = "";
    public bool EmailConfirmed { get; set; }
    public string? ProfileImagePath { get; set; }
}

public sealed class ProfilePageViewModel
{
    public ProfileViewModel Profile { get; set; } = new();
    public ChangePasswordViewModel Password { get; set; } = new();
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = Msg.Required), DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), RegularExpression(Msg.PasswordPattern, ErrorMessage = Msg.Password), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = Msg.Confirm)] public string ConfirmPassword { get; set; } = "";
}

public sealed class AddressFormViewModel
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = Msg.Required)] public int GovernorateId { get; set; }
    [Required(ErrorMessage = Msg.Required), StringLength(100, ErrorMessage = Msg.TooLong)] public string City { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), StringLength(200, ErrorMessage = Msg.TooLong)] public string Street { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), StringLength(100, ErrorMessage = Msg.TooLong)] public string Building { get; set; } = "";
    [StringLength(300, ErrorMessage = Msg.TooLong)] public string? Notes { get; set; }
    [RegularExpression(Msg.PhonePattern, ErrorMessage = Msg.Phone)] public string? Phone { get; set; }
    public bool IsDefault { get; set; }
}

public sealed class AddressPageViewModel
{
    public AddressFormViewModel Form { get; set; } = new();
    public IReadOnlyList<AddressDto> Addresses { get; set; } = [];
    public IReadOnlyList<GovernorateDto> Governorates { get; set; } = [];
}

public sealed class SellerApplyViewModel
{
    [Required(ErrorMessage = Msg.Required), StringLength(200, ErrorMessage = Msg.TooLong)] public string BusinessName { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), StringLength(1000, ErrorMessage = Msg.TooLong)] public string Description { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), RegularExpression(Msg.PhonePattern, ErrorMessage = Msg.Phone)] public string Phone { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), RegularExpression(@"^\d{14}$", ErrorMessage = "National ID must be exactly 14 digits.|الرقم القومي يجب أن يكون ١٤ رقمًا بالضبط.")] public string NationalId { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), StringLength(250, ErrorMessage = Msg.TooLong)] public string Location { get; set; } = "";
    [Required(ErrorMessage = Msg.Required)] public IFormFile? NationalIdFront { get; set; }
    [Required(ErrorMessage = Msg.Required)] public IFormFile? NationalIdBack { get; set; }
}

public sealed class SellerApplyPageViewModel
{
    public SellerApplyViewModel Form { get; set; } = new();
    public SellerApplicationDto? Latest { get; set; }
    public bool IsSeller { get; set; }
}

public sealed class CreateStaffViewModel
{
    [Required(ErrorMessage = Msg.Required)] public string Role { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), StringLength(150, ErrorMessage = Msg.TooLong)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = Msg.Required), EmailAddress(ErrorMessage = Msg.Email)] public string Email { get; set; } = "";
    [RegularExpression(Msg.PhonePattern, ErrorMessage = Msg.Phone)] public string? Phone { get; set; }
    [Required(ErrorMessage = Msg.Required), DataType(DataType.Password)] public string Password { get; set; } = "";
    public int? HubId { get; set; }
}
