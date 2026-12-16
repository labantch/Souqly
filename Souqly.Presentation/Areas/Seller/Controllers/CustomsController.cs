using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.CustomRequests;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = "Seller")]
[Route("seller/customs")]
public class CustomsController(ICustomRequestService customRequestService) : Controller
{
    private const string IndexView = "~/Views/Areas/Seller/Views/Customs/Index.cshtml";
    private const string DetailsView = "~/Views/Areas/Seller/Views/Customs/Details.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sellerId = GetUserId();
        var requests = await customRequestService.GetSellerRequestsAsync(sellerId);
        var viewModels = requests.Select(OrderViewModelMapper.ToCustomRequestDetailViewModel).ToList();
        return View(IndexView, viewModels);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0) return NotFound();

        var sellerId = GetUserId();
        var request = await customRequestService.GetByIdAsync(id, sellerId);
        if (request == null)
            return NotFound();

        return View(DetailsView, OrderViewModelMapper.ToCustomRequestDetailViewModel(request));
    }

    [HttpPost("quote")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quote([FromForm] SellerQuoteViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("Please enter a valid quote price and preparation days.");
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        var sellerId = GetUserId();
        try
        {
            await customRequestService.SendQuoteAsync(model.Id, sellerId, model.QuotePrice, model.PrepDays);
            TempData["SuccessMessage"] = "Quote sent to the customer (valid for 48 hours).";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost("decline")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline([FromForm] SellerDeclineCustomRequestViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = FirstModelError("A decline reason is required.");
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        var sellerId = GetUserId();
        try
        {
            await customRequestService.DeclineRequestAsync(model.Id, sellerId, model.Reason);
            TempData["SuccessMessage"] = "Custom request declined.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = model.Id });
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
