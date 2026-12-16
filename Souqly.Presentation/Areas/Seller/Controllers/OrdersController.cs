using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = "Seller")]
[Route("seller/orders")]
public class OrdersController(ISellerOrderService sellerOrderService) : Controller
{
    private const string IndexView = "~/Views/Areas/Seller/Views/Orders/Index.cshtml";
    private const string DetailsView = "~/Views/Areas/Seller/Views/Orders/Details.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sellerId = GetUserId();
        var orders = await sellerOrderService.GetSellerOrdersAsync(sellerId);
        var viewModels = orders.Select(OrderViewModelMapper.ToSellerOrderDetailViewModel).ToList();
        return View(IndexView, viewModels);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0) return NotFound();

        var sellerId = GetUserId();
        var order = await sellerOrderService.GetSellerOrderByIdAsync(id, sellerId);
        if (order == null)
            return NotFound();

        return View(DetailsView, OrderViewModelMapper.ToSellerOrderDetailViewModel(order));
    }

    [HttpPost("{id:int}/accept")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        if (id <= 0) return NotFound();

        var sellerId = GetUserId();
        try
        {
            await sellerOrderService.AcceptOrderAsync(id, sellerId);
            TempData["SuccessMessage"] = "Order accepted. Preparation deadline and estimated delivery date calculated.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, [FromForm] SellerRejectOrderViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("Invalid rejection details.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var sellerId = GetUserId();
        try
        {
            await sellerOrderService.RejectOrderAsync(id, sellerId, model.Reason);
            TempData["SuccessMessage"] = "Order rejected and stock restored.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, [FromForm] SellerOrderStatusUpdateViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("Invalid order status request.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var sellerId = GetUserId();
        try
        {
            await sellerOrderService.UpdateStatusAsync(id, sellerId, model.NewStatus, model.Reason);
            TempData["SuccessMessage"] = $"Order status updated to {model.NewStatus}.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/fulfillment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateFulfillment(int id, [FromForm] SellerFulfillmentUpdateViewModel model)
    {
        if (id <= 0) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("Invalid fulfillment tracking details.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var sellerId = GetUserId();
        try
        {
            await sellerOrderService.UpdateFulfillmentInfoAsync(id, sellerId, model.SellerCourierName, model.SellerTrackingRef);
            TempData["SuccessMessage"] = "Fulfillment tracking details updated.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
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
