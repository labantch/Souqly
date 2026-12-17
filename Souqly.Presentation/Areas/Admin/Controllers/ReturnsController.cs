using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/returns")]
public class ReturnsController(
    IReturnRequestService returnRequestService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Returns/Index.cshtml";
    private const string ReviewView = "~/Views/Areas/Admin/Views/Returns/Review.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var requests = await returnRequestService.GetAllReturnRequestsAsync();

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

    [HttpGet("{returnRequestId:int}/review")]
    public async Task<IActionResult> Review(int returnRequestId)
    {
        var request = await returnRequestService.GetReturnRequestByIdAsync(returnRequestId);
        if (request == null)
            return NotFound();

        var viewModel = new ReviewReturnRequestViewModel
        {
            ReturnRequestId = request.Id,
            Status = request.Status,
            RefundAmount = request.RefundAmount
        };

        return View(ReviewView, viewModel);
    }

    [HttpPost("{returnRequestId:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int returnRequestId, ReviewReturnRequestViewModel model)
    {
        if (!ModelState.IsValid)
            return View("~/Views/Areas/Admin/Views/Returns/Review.cshtml", model);

        try
        {
            await returnRequestService.ReviewReturnRequestAsync(new ReviewReturnRequestDto
            {
                ReturnRequestId = model.ReturnRequestId,
                Status = model.Status,
                ReviewedByUserId = GetUserId(),
                RejectionReason = model.RejectionReason,
                ReturnShipmentId = model.ReturnShipmentId,
                RefundAmount = model.RefundAmount
            });

            TempData["SuccessMessage"] = "Return request reviewed.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("~/Views/Areas/Admin/Views/Returns/Review.cshtml", model);
        }
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
