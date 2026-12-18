using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/disputes")]
public class DisputesController(
    IDisputeService disputeService) : Controller
{
    private const string CreateView = "~/Views/Areas/Customer/Views/Disputes/Create.cshtml";
    private const string IndexView = "~/Views/Areas/Customer/Views/Disputes/Index.cshtml";

    [HttpGet("create")]
    public IActionResult Create() => View(CreateView, new CreateDisputeViewModel());

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDisputeViewModel model)
    {
        var userId = GetUserId();

        if (!ModelState.IsValid)
            return View(CreateView, model);

        try
        {
            var dto = new CreateDisputeDto
            {
                SellerOrderId = model.SellerOrderId,
                OrderItemId = model.OrderItemId,
                Reason = model.Reason,
                Description = model.Description,
                UserId = userId
            };

            await disputeService.CreateDisputeAsync(dto);
            TempData["SuccessMessage"] = "Dispute submitted.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(CreateView, model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var disputes = await disputeService.GetDisputesByUserAsync(userId);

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

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
