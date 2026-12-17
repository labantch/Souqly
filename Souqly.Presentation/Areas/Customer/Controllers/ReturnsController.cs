using System.IO;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/returns")]
public class ReturnsController(
    IReturnRequestService returnRequestService,
    IWebHostEnvironment env) : Controller
{
    private const string CreateView = "~/Views/Areas/Customer/Views/Returns/Create.cshtml";
    private const string IndexView = "~/Views/Areas/Customer/Views/Returns/Index.cshtml";
    private const string DetailsView = "~/Views/Areas/Customer/Views/Returns/Details.cshtml";

    [HttpGet("create")]
    public IActionResult Create() => View(CreateView, new CreateReturnRequestViewModel());

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReturnRequestViewModel model)
    {
        var userId = GetUserId();

        if (!ModelState.IsValid)
            return View(CreateView, model);

        try
        {
            var dto = new CreateReturnRequestDto
            {
                SellerOrderId = model.SellerOrderId,
                OrderItemId = model.OrderItemId,
                ShipmentId = model.ShipmentId,
                Reason = model.Reason,
                Description = model.Description,
                UserId = userId
            };

            await returnRequestService.CreateReturnRequestAsync(dto);
            TempData["SuccessMessage"] = "Return request submitted.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(CreateView, model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var requests = await returnRequestService.GetReturnRequestsByUserAsync(userId);

        var viewModels = requests.Select(r => new ReturnRequestViewModel
        {
            Id = r.Id,
            SellerOrderId = r.SellerOrderId,
            OrderItemId = r.OrderItemId,
            Reason = r.Reason,
            Description = r.Description,
            Status = r.Status,
            RequestedAt = r.RequestedAt,
            RefundAmount = r.RefundAmount
        }).ToList();

        return View(IndexView, viewModels);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var userId = GetUserId();
        var request = await returnRequestService.GetReturnRequestByIdAsync(id);
        if (request == null || request.UserId != userId)
            return NotFound();

        var viewModel = new ReturnRequestViewModel
        {
            Id = request.Id,
            SellerOrderId = request.SellerOrderId,
            OrderItemId = request.OrderItemId,
            Reason = request.Reason,
            Description = request.Description,
            Status = request.Status,
            RequestedAt = request.RequestedAt,
            RefundAmount = request.RefundAmount
        };

        return View(DetailsView, viewModel);
    }

    [HttpPost("{returnRequestId:int}/photos")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadPhoto(int returnRequestId, IFormFile file, string? caption)
    {
        var userId = GetUserId();

        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "No file provided.");
            return RedirectToAction(nameof(Details), new { id = returnRequestId });
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowed.Contains(ext))
        {
            ModelState.AddModelError(string.Empty, "Only JPG, PNG, and WebP images are allowed.");
            return RedirectToAction(nameof(Details), new { id = returnRequestId });
        }

        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "return-photos");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);

        await using var source = file.OpenReadStream();
        await using var dest = System.IO.File.Create(filePath);
        await source.CopyToAsync(dest);

        var fileUrl = $"/uploads/return-photos/{fileName}";

        try
        {
            await returnRequestService.UploadReturnPhotoAsync(returnRequestId, userId, fileUrl, caption);
            TempData["SuccessMessage"] = "Return photo uploaded.";
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return RedirectToAction(nameof(Details), new { id = returnRequestId });
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
