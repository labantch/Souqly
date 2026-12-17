using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/payouts")]
public class PayoutsController(
    IPayoutService payoutService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Payouts/Index.cshtml";
    private const string ReviewView = "~/Views/Areas/Admin/Views/Payouts/Review.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var payouts = await payoutService.GetAllPayoutsAsync();

        var viewModels = payouts.Select(p => new PayoutViewModel
        {
            Id = p.Id,
            StorefrontId = p.StorefrontId,
            Amount = p.Amount,
            Method = p.Method,
            Status = p.Status,
            Reference = p.Reference,
            RequestedAt = p.RequestedAt,
            ProcessedAt = p.ProcessedAt,
            Notes = p.Notes,
            CreatedAt = p.CreatedAt
        }).ToList();

        return View(IndexView, viewModels);
    }

    [HttpGet("{payoutId:int}/review")]
    public async Task<IActionResult> Review(int payoutId)
    {
        var payout = await payoutService.GetPayoutByIdAsync(payoutId);
        if (payout == null)
            return NotFound();

        var viewModel = new ReviewPayoutViewModel
        {
            PayoutId = payout.Id,
            Status = payout.Status
        };

        return View(ReviewView, viewModel);
    }

    [HttpPost("{payoutId:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int payoutId, ReviewPayoutViewModel model)
    {
        if (!ModelState.IsValid)
            return View("~/Views/Areas/Admin/Views/Payouts/Review.cshtml", model);

        try
        {
            await payoutService.ReviewPayoutAsync(new ReviewPayoutDto
            {
                PayoutId = model.PayoutId,
                Status = model.Status,
                ReviewedByUserId = GetUserId(),
                Notes = model.Notes
            });

            TempData["SuccessMessage"] = "Payout reviewed.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("~/Views/Areas/Admin/Views/Payouts/Review.cshtml", model);
        }
    }

    [HttpPost("{payoutId:int}/process")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Process(int payoutId)
    {
        try
        {
            await payoutService.ProcessPayoutAsync(new ProcessPayoutDto
            {
                PayoutId = payoutId,
                ProcessedByUserId = GetUserId(),
                Success = true
            });

            TempData["SuccessMessage"] = "Payout processed.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
