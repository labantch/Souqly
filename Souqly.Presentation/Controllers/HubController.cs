using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.Interfaces.Services.Hubs;

namespace Souqly.Presentation.Controllers;

[Authorize(Roles = "HubStaff")]
[Route("hub")]
public sealed class HubController(IHubWorkflowService workflow, IWebHostEnvironment environment) : Controller
{
    private const string InboxView = "~/Views/Areas/Hub/Views/Inbox/Index.cshtml";
    private const string ReceiveView = "~/Views/Areas/Hub/Views/Receive/Details.cshtml";
    private const string QualityView = "~/Views/Areas/Hub/Views/Qc/Details.cshtml";
    private const string PackView = "~/Views/Areas/Hub/Views/Pack/Details.cshtml";

    [HttpGet("")]
    public IActionResult Index() => RedirectToAction(nameof(Inbox));

    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken cancellationToken) =>
        View(InboxView, await workflow.GetInboxAsync(GetUserId(), cancellationToken));

    [HttpGet("api/inbox")]
    public async Task<IActionResult> InboxApi(CancellationToken cancellationToken) =>
        Ok(await workflow.GetInboxAsync(GetUserId(), cancellationToken));

    [HttpGet("{sellerOrderId:int}/receive")]
    public async Task<IActionResult> ReceivePage(int sellerOrderId, CancellationToken cancellationToken)
    {
        var model = await workflow.GetOrderAsync(GetUserId(), sellerOrderId, cancellationToken);
        return model is null ? NotFound() : View(ReceiveView, model);
    }

    [HttpPost("receive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive([FromForm] ReceiveHubOrderDto request, [FromForm] List<IFormFile>? photos, CancellationToken cancellationToken)
    {
        request.PhotoPaths = await SavePhotosAsync(photos, cancellationToken);
        await workflow.ReceiveAsync(GetUserId(), request, cancellationToken);
        return RedirectToAction(nameof(Inbox));
    }

    [HttpPost("api/receive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReceiveApi([FromBody] ReceiveHubOrderDto request, CancellationToken cancellationToken)
    {
        await workflow.ReceiveAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{sellerOrderId:int}/qc")]
    public async Task<IActionResult> QualityCheckPage(int sellerOrderId, CancellationToken cancellationToken)
    {
        var model = await workflow.GetOrderAsync(GetUserId(), sellerOrderId, cancellationToken);
        return model is null ? NotFound() : View(QualityView, model);
    }

    [HttpPost("{sellerOrderId:int}/quality-check")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QualityCheck(int sellerOrderId, [FromForm] QualityCheckHubOrderDto request, [FromForm] List<IFormFile>? photos, CancellationToken cancellationToken)
    {
        request.PhotoPaths = await SavePhotosAsync(photos, cancellationToken);
        await workflow.QualityCheckAsync(GetUserId(), sellerOrderId, request, cancellationToken);
        return RedirectToAction(nameof(Inbox));
    }

    [HttpPost("api/{sellerOrderId:int}/quality-check")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QualityCheckApi(int sellerOrderId, [FromBody] QualityCheckHubOrderDto request, CancellationToken cancellationToken)
    {
        await workflow.QualityCheckAsync(GetUserId(), sellerOrderId, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{sellerOrderId:int}/pack")]
    public async Task<IActionResult> PackPage(int sellerOrderId, CancellationToken cancellationToken)
    {
        var model = await workflow.GetOrderAsync(GetUserId(), sellerOrderId, cancellationToken);
        return model is null ? NotFound() : View(PackView, model);
    }

    [HttpPost("{sellerOrderId:int}/pack")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pack(int sellerOrderId, [FromForm] PackHubOrderDto request, [FromForm] List<IFormFile>? photos, CancellationToken cancellationToken)
    {
        request.PhotoPaths = await SavePhotosAsync(photos, cancellationToken);
        await workflow.PackAsync(GetUserId(), sellerOrderId, request, cancellationToken);
        return RedirectToAction(nameof(Inbox));
    }

    [HttpPost("{sellerOrderId:int}/dispatch")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Dispatch(int sellerOrderId, CancellationToken cancellationToken)
    {
        await workflow.DispatchAsync(GetUserId(), sellerOrderId, cancellationToken);
        return RedirectToAction(nameof(Inbox));
    }

    private async Task<IReadOnlyCollection<string>> SavePhotosAsync(IEnumerable<IFormFile>? photos, CancellationToken cancellationToken)
    {
        if (photos is null) return Array.Empty<string>();
        var files = photos.Where(file => file is not null && file.Length > 0).ToList();
        if (files.Count > 10) throw new ArgumentException("A maximum of 10 photos can be uploaded per operation.");

        var uploadDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "HubUploads");
        Directory.CreateDirectory(uploadDirectory);
        var savedPaths = new List<string>(files.Count);

        foreach (var file in files)
        {
            if (file.Length > 5 * 1024 * 1024) throw new ArgumentException("Each hub photo must be 5 MB or smaller.");
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var valid = extension switch
            {
                ".jpg" or ".jpeg" => string.Equals(file.ContentType, "image/jpeg", StringComparison.OrdinalIgnoreCase),
                ".png" => string.Equals(file.ContentType, "image/png", StringComparison.OrdinalIgnoreCase),
                ".webp" => string.Equals(file.ContentType, "image/webp", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
            if (!valid) throw new ArgumentException("Only JPG, PNG and WebP images are allowed.");

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var destination = Path.Combine(uploadDirectory, fileName);
            await using var source = file.OpenReadStream();
            var signature = new byte[12];
            var bytesRead = await source.ReadAsync(signature.AsMemory(0, signature.Length), cancellationToken);
            var validSignature = extension switch
            {
                ".jpg" or ".jpeg" => bytesRead >= 3 && signature[0] == 0xFF && signature[1] == 0xD8 && signature[2] == 0xFF,
                ".png" => bytesRead >= 8 && signature.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                ".webp" => bytesRead >= 12 && System.Text.Encoding.ASCII.GetString(signature, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(signature, 8, 4) == "WEBP",
                _ => false
            };
            if (!validSignature) throw new ArgumentException("The uploaded file content does not match a supported image format.");
            source.Position = 0;
            await using (var destinationStream = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                await source.CopyToAsync(destinationStream, cancellationToken);
            savedPaths.Add(fileName);
        }

        return savedPaths;
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
