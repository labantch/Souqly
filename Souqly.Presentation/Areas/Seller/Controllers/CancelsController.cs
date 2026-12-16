using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = "Seller")]
[Route("seller/cancels")]
public class CancelsController(ICancellationService cancellationService) : Controller
{
    private const string IndexView = "~/Views/Areas/Seller/Views/Cancels/Index.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sellerId = GetUserId();
        var requests = await cancellationService.GetSellerCancellationRequestsAsync(sellerId);
        var viewModels = requests.Select(OrderViewModelMapper.ToCancellationItemViewModel).ToList();
        return View(IndexView, viewModels);
    }

    [HttpPost("{id:int}/approve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, [FromForm] CancellationDecisionViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("Invalid approval input.");
            return RedirectToAction(nameof(Index));
        }

        var sellerId = GetUserId();
        try
        {
            await cancellationService.ApproveCancellationAsync(id, sellerId, model.DecisionReason, model.RestockOutcome);
            TempData["SuccessMessage"] = "Cancellation approved and order status updated.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, [FromForm] CancellationDecisionViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.DecisionReason))
        {
            TempData["ErrorMessage"] = FirstModelError("A rejection reason is required.");
            return RedirectToAction(nameof(Index));
        }

        var sellerId = GetUserId();
        try
        {
            await cancellationService.RejectCancellationAsync(id, sellerId, model.DecisionReason);
            TempData["SuccessMessage"] = "Cancellation request rejected.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private string FirstModelError(string fallback) =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
        ?? fallback;

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
