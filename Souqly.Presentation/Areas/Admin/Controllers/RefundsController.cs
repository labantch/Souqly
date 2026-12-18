using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/refunds")]
public class RefundsController(
    IRefundService refundService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Refunds/Index.cshtml";
    private const string ReviewView = "~/Views/Areas/Admin/Views/Refunds/Review.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var refunds = await refundService.GetAllRefundsAsync();

        var viewModels = refunds.Select(r => new RefundViewModel
        {
            Id = r.Id,
            PaymentId = r.PaymentId,
            SellerOrderId = r.SellerOrderId,
            Amount = r.Amount,
            Reason = r.Reason,
            Status = r.Status,
            CreatedAt = r.CreatedAt,
            ReviewedAt = r.ReviewedAt,
            AdminNote = r.AdminNote
        }).ToList();

        return View(IndexView, viewModels);
    }

    [HttpGet("{refundId:int}/review")]
    public async Task<IActionResult> Review(int refundId)
    {
        var refund = await refundService.GetRefundByIdAsync(refundId);
        if (refund == null)
            return NotFound();

        var viewModel = new ReviewRefundViewModel
        {
            RefundId = refund.Id,
            Status = refund.Status
        };

        return View(ReviewView, viewModel);
    }

    [HttpPost("{refundId:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int refundId, ReviewRefundViewModel model)
    {
        if (!ModelState.IsValid)
            return View("~/Views/Areas/Admin/Views/Refunds/Review.cshtml", model);

        try
        {
            await refundService.ReviewRefundAsync(new ReviewRefundDto
            {
                RefundId = model.RefundId,
                Status = model.Status,
                ReviewedByUserId = GetUserId(),
                AdminNote = model.AdminNote
            });

            TempData["SuccessMessage"] = "Refund reviewed.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("~/Views/Areas/Admin/Views/Refunds/Review.cshtml", model);
        }
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
