using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/orders")]
public class OrdersController(
    IOrderService orderService,
    ICancellationService cancellationService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Orders/Index.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await orderService.GetAllOrdersAsync();
        var escalated = await cancellationService.GetEscalatedCancellationRequestsAsync();

        var viewModel = new AdminOrdersViewModel
        {
            Orders = orders.Select(OrderViewModelMapper.ToOrderDetailViewModel).ToList(),
            EscalatedCancellations = escalated.Select(OrderViewModelMapper.ToCancellationItemViewModel).ToList()
        };

        return View(IndexView, viewModel);
    }

    [HttpPost("cancellations/{id:int}/approve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveCancellation(int id, [FromForm] CancellationDecisionViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("Invalid cancellation approval details.");
            return RedirectToAction(nameof(Index));
        }

        var adminId = GetUserId();
        try
        {
            await cancellationService.ApproveCancellationAsync(id, adminId, model.DecisionReason, model.RestockOutcome);
            TempData["SuccessMessage"] = "Escalated cancellation approved.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("cancellations/{id:int}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectCancellation(int id, [FromForm] CancellationDecisionViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.DecisionReason))
        {
            TempData["ErrorMessage"] = FirstModelError("A rejection reason is required.");
            return RedirectToAction(nameof(Index));
        }

        var adminId = GetUserId();
        try
        {
            await cancellationService.RejectCancellationAsync(id, adminId, model.DecisionReason);
            TempData["SuccessMessage"] = "Escalated cancellation rejected.";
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
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid admin identity.");
    }
}
