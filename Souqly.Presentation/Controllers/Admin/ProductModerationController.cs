
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Constants;

namespace Souqly.Presentation.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
[Route("admin/products")]
public class ProductModerationController : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/ProductModeration/Index.cshtml";
    private const string DetailsView = "~/Views/Areas/Admin/Views/ProductModeration/Details.cshtml";

    private readonly IProductService _productService;
    private readonly IReviewService _reviewService;

    public ProductModerationController(
        IProductService productService,
        IReviewService reviewService)
    {
        _productService = productService;
        _reviewService = reviewService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var pendingProducts = await _productService.GetPendingApprovalAsync();
        return View(IndexView, pendingProducts);
    }

    [HttpGet("details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product == null)
            return NotFound();

        ViewBag.Reviews = await _reviewService.GetProductReviewsAsync(id, includeHidden: true);
        return View(DetailsView, product);
    }

    [HttpPost("approve/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adminId = GetCurrentUserId();
        if (adminId == Guid.Empty)
            return Challenge();

        try
        {
            await _productService.ApproveAsync(id, adminId);
            TempData["SuccessMessage"] = "Product approved and published.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("reject/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string rejectReason)
    {
        var adminId = GetCurrentUserId();
        if (adminId == Guid.Empty)
            return Challenge();

        try
        {
            await _productService.RejectAsync(id, adminId, rejectReason);
            TempData["SuccessMessage"] = "Product rejected.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("hidden/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetHidden(int id, bool isHidden)
    {
        var adminId = GetCurrentUserId();
        if (adminId == Guid.Empty)
            return Challenge();

        try
        {
            await _productService.SetHiddenAsync(id, adminId, isHidden);
            TempData["SuccessMessage"] = isHidden
                ? "Product hidden from catalog."
                : "Product restored to catalog.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("review-hidden")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetReviewHidden(int reviewId, int productId, bool isHidden)
    {
        try
        {
            await _reviewService.SetHiddenAsync(reviewId, isHidden);
            TempData["SuccessMessage"] = isHidden ? "Review hidden." : "Review unhidden.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = productId });
    }

    private Guid GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idValue, out var guid) ? guid : Guid.Empty;
    }
}
