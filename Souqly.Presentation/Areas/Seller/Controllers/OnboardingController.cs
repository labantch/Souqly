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
public class OnboardingController(ISellerApplicationService applications, IWebHostEnvironment env) : Controller
{
    private const string ApplyView = "~/Views/Areas/Seller/Views/Onboarding/Apply.cshtml";
    private const long MaxDocBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };

    [HttpGet(""), HttpGet("apply")]
    public Task<IActionResult> Apply() => PageAsync(new SellerApplyViewModel());

    [HttpPost("apply"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply([Bind(Prefix = "Form")] SellerApplyViewModel form)
    {
        ValidateDoc(form.NationalIdFront, "Form.NationalIdFront");
        ValidateDoc(form.NationalIdBack, "Form.NationalIdBack");

        if (ModelState.IsValid)
        {
            string? frontPath = null;
            string? backPath = null;
            try
            {
                frontPath = await SaveDocAsync(form.NationalIdFront!, "front");
                backPath = await SaveDocAsync(form.NationalIdBack!, "back");

                await applications.SubmitAsync(User.UserId(), form.BusinessName, form.Description, form.Phone, form.NationalId, form.Location, frontPath, backPath);
                TempData["Success"] = L.T("Application submitted. We'll review it soon.", "تم إرسال الطلب. سنراجعه قريبًا.");
                return RedirectToAction(nameof(Apply));
            }
            catch (IdentityRuleException ex)
            {
                TryDelete(frontPath);
                TryDelete(backPath);
                ModelState.AddModelError(string.Empty, L.M(ex.Message));
            }
            catch
            {
                TryDelete(frontPath);
                TryDelete(backPath);
                throw;
            }
        }
        return await PageAsync(form);
    }

    private void ValidateDoc(IFormFile? file, string field)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(field, L.T("This file is required.", "هذا الملف مطلوب."));
            return;
        }
        if (file.Length > MaxDocBytes)
        {
            ModelState.AddModelError(field, L.T("File is too large (max 5 MB).", "حجم الملف كبير (الحد الأقصى 5 ميجابايت)."));
            return;
        }
        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            ModelState.AddModelError(field, L.T("Allowed formats: JPG, PNG, WEBP, PDF.", "الصيغ المسموحة: JPG, PNG, WEBP, PDF."));
            return;
        }

        Span<byte> header = stackalloc byte[12];
        int read;
        using (var s = file.OpenReadStream())
            read = s.Read(header);
        var isPdf = read >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46; // %PDF
        var isJpeg = read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebP = read >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        var ok = ext.ToLowerInvariant() switch
        {
            ".pdf" => isPdf,
            ".jpg" or ".jpeg" => isJpeg,
            ".png" => isPng,
            ".webp" => isWebP,
            _ => false
        };
        if (!ok)
            ModelState.AddModelError(field, L.T("The file content does not match its type.", "محتوى الملف لا يطابق نوعه."));
    }

    private async Task<string> SaveDocAsync(IFormFile file, string label)
    {
        var folder = Path.Combine(env.WebRootPath, "uploads", "seller-id");
        Directory.CreateDirectory(folder);
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var name = $"{User.UserId()}-{label}-{Guid.NewGuid():N}{ext}";
        var full = Path.Combine(folder, name);
        try
        {
            await using var stream = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await file.CopyToAsync(stream);
        }
        catch
        {
            TryDeletePhysical(full);
            throw;
        }
        return $"/uploads/seller-id/{name}";
    }

    private void TryDelete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        const string prefix = "/uploads/seller-id/";
        if (!relativePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;
        var fileName = relativePath[prefix.Length..];
        if (fileName.Contains('/') || fileName.Contains('\\') || fileName.Contains("..")) return;
        var root = Path.GetFullPath(Path.Combine(env.WebRootPath, "uploads", "seller-id"));
        var full = Path.GetFullPath(Path.Combine(root, fileName));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;
        TryDeletePhysical(full);
    }

    private static void TryDeletePhysical(string path)
    {
        try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); } catch { }
    }

    private async Task<IActionResult> PageAsync(SellerApplyViewModel form) => View(ApplyView, new SellerApplyPageViewModel
    {
        Form = form,
        Latest = await applications.GetLatestForUserAsync(User.UserId()),
        IsSeller = User.IsInRole(AppRoles.Seller)
    });
}
