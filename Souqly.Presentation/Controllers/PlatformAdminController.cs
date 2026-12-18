using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Platform;
using Souqly.Business.Interfaces.Services.Platform;

namespace Souqly.Presentation.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/platform")]
public sealed class PlatformAdminController(IPlatformAdminService settings, IAuditLogService audit) : Controller
{
    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken cancellationToken) =>
        View("~/Views/Areas/Admin/Views/Settings/Index.cshtml", await settings.GetSettingsAsync(cancellationToken));

    [HttpGet("api/settings")]
    public async Task<IActionResult> SettingsApi(CancellationToken cancellationToken) => Ok(await settings.GetSettingsAsync(cancellationToken));

    [HttpPut("settings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSetting([FromBody] SystemSettingDto request, CancellationToken cancellationToken)
    {
        await settings.SaveSettingAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("settings/save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettingForm([FromForm] SystemSettingDto request, CancellationToken cancellationToken)
    {
        await settings.SaveSettingAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Settings));
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs([FromQuery] int take = 100, CancellationToken cancellationToken = default) =>
        View("~/Views/Areas/Admin/Views/Audit/Index.cshtml", await audit.GetLatestAsync(take, cancellationToken));

    [HttpGet("api/audit-logs")]
    public async Task<IActionResult> AuditLogsApi([FromQuery] int take = 100, CancellationToken cancellationToken = default) =>
        Ok(await audit.GetLatestAsync(take, cancellationToken));

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid admin identity.");
    }
}
