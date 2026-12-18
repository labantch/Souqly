using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.Interfaces.Services.Hubs;

namespace Souqly.Presentation.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/hubs")]
public sealed class HubAdminController(IHubConfigurationService hubs, IHubAdminService hubAdmin, IWebHostEnvironment environment) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View("~/Views/Areas/Admin/Views/Hubs/Index.cshtml", await hubs.GetAllAsync(cancellationToken));

    [HttpGet("api")]
    public async Task<IActionResult> IndexApi(CancellationToken cancellationToken) => Ok(await hubs.GetAllAsync(cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromBody] HubConfigurationDto request, CancellationToken cancellationToken)
    {
        var id = await hubs.SaveAsync(GetUserId(), request, cancellationToken);
        return Ok(new { id });
    }

    [HttpPost("save-form")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveForm([FromForm] HubConfigurationDto request, CancellationToken cancellationToken)
    {
        await hubs.SaveAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("transits")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTransit([FromBody] HubTransitDto request, CancellationToken cancellationToken)
    {
        await hubs.SaveTransitAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("transits/form")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTransitForm([FromForm] HubTransitDto request, CancellationToken cancellationToken)
    {
        await hubs.SaveTransitAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("governorate-assignments")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignGovernorate([FromBody] HubGovernorateAssignmentDto request, CancellationToken cancellationToken)
    {
        await hubs.AssignGovernorateAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("governorate-assignments/form")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignGovernorateForm([FromForm] HubGovernorateAssignmentDto request, CancellationToken cancellationToken)
    {
        await hubs.AssignGovernorateAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("holidays")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddHoliday([FromBody] HubHolidayDto request, CancellationToken cancellationToken)
    {
        await hubs.AddHolidayAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("holidays/form")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddHolidayForm([FromForm] HubHolidayDto request, CancellationToken cancellationToken)
    {
        await hubs.AddHolidayAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignStaff([FromBody] HubStaffAssignmentDto request, CancellationToken cancellationToken)
    {
        await hubs.AssignStaffAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("staff/form")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignStaffForm([FromForm] HubStaffAssignmentDto request, CancellationToken cancellationToken)
    {
        await hubs.AssignStaffAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("exceptions")]
    public async Task<IActionResult> Exceptions(CancellationToken cancellationToken) =>
        View("~/Views/Areas/Admin/Views/Exceptions/Index.cshtml", await hubAdmin.GetOpenExceptionsAsync(cancellationToken));

    [HttpGet("api/exceptions")]
    public async Task<IActionResult> ExceptionsApi(CancellationToken cancellationToken) => Ok(await hubAdmin.GetOpenExceptionsAsync(cancellationToken));

    [HttpGet("photos/{photoId:int}")]
    public async Task<IActionResult> Photo(int photoId, CancellationToken cancellationToken)
    {
        var photo = await hubAdmin.GetPhotoAsync(photoId, cancellationToken);
        if (photo is null) return NotFound();
        var fileName = Path.GetFileName(photo.FileName);
        if (!string.Equals(fileName, photo.FileName, StringComparison.Ordinal)) return NotFound();
        var path = Path.Combine(environment.ContentRootPath, "App_Data", "HubUploads", fileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
        return PhysicalFile(path, contentType);
    }

    [HttpPost("exceptions/resolve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveException([FromBody] ResolveHubExceptionDto request, CancellationToken cancellationToken)
    {
        await hubAdmin.ResolveExceptionAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("exceptions/resolve-form")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveExceptionForm([FromForm] ResolveHubExceptionDto request, CancellationToken cancellationToken)
    {
        await hubAdmin.ResolveExceptionAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Exceptions));
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid admin identity.");
    }
}
