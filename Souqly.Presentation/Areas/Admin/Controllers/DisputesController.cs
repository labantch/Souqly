using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/disputes")]
public class DisputesController(
    IDisputeService disputeService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Disputes/Index.cshtml";
    private const string ResolveView = "~/Views/Areas/Admin/Views/Disputes/Resolve.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var disputes = await disputeService.GetAllDisputesAsync();

        var viewModels = disputes.Select(d => new DisputeViewModel
        {
            Id = d.Id,
            SellerOrderId = d.SellerOrderId,
            Reason = d.Reason,
            Description = d.Description,
            Status = d.Status,
            Resolution = d.Resolution,
            CreatedAt = d.CreatedAt,
            ResolvedAt = d.ResolvedAt
        }).ToList();

        return View(IndexView, viewModels);
    }

    [HttpGet("{disputeId:int}/resolve")]
    public async Task<IActionResult> Resolve(int disputeId)
    {
        var dispute = await disputeService.GetDisputeByIdAsync(disputeId);
        if (dispute == null)
            return NotFound();

        var viewModel = new ResolveDisputeViewModel
        {
            DisputeId = dispute.Id,
            Status = dispute.Status,
            Resolution = dispute.Resolution
        };

        return View(ResolveView, viewModel);
    }

    [HttpPost("{disputeId:int}/resolve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int disputeId, ResolveDisputeViewModel model)
    {
        if (!ModelState.IsValid)
            return View("~/Views/Areas/Admin/Views/Disputes/Resolve.cshtml", model);

        try
        {
            await disputeService.ResolveDisputeAsync(new ResolveDisputeDto
            {
                DisputeId = model.DisputeId,
                Status = model.Status,
                Resolution = model.Resolution,
                ResolvedByUserId = GetUserId()
            });

            TempData["SuccessMessage"] = "Dispute resolved.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("~/Views/Areas/Admin/Views/Disputes/Resolve.cshtml", model);
        }
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
