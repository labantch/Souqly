using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Catalog;

namespace Souqly.Presentation.Controllers.Admin;

[Area("Admin")]
//[Authorize(Roles = "Administrator")]
public class ReviewModerationController : Controller
{
    private readonly IReviewService _reviewService;

    public ReviewModerationController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? filter)
    {
        bool? isHidden = filter switch
        {
            "hidden" => true,
            "visible" => false,
            _ => null
        };

        ViewBag.Filter = filter ?? "all";

        var reviews = await _reviewService.GetAllReviewsAsync(isHidden);
        return View(reviews);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetHidden(int reviewId, bool isHidden, string? filter)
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

        return RedirectToAction(nameof(Index), new { filter });
    }
}