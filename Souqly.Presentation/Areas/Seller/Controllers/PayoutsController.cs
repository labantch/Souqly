using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Catalog;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = Souqly.Domain.Constants.AppRoles.Seller)]
[Route("seller/payouts")]
public class PayoutsController(
    IPayoutService payoutService,
    IEarningsService earningsService,
    IGenericRepository<Storefront, int> storefrontRepository) : Controller
{
    private const string CreateView = "~/Views/Areas/Seller/Views/Payouts/Create.cshtml";
    private const string IndexView = "~/Views/Areas/Seller/Views/Payouts/Index.cshtml";

    [HttpGet("create")]
    public async Task<IActionResult> Create()
    {
        var userId = GetUserId();
        var storefrontId = await GetStorefrontIdByUserIdAsync(userId);
        var availableBalance = await earningsService.GetAvailableBalanceAsync(storefrontId);

        ViewData["AvailableBalance"] = availableBalance;
        ViewData["StorefrontId"] = storefrontId;

        return View(CreateView, new CreatePayoutViewModel());
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePayoutViewModel model)
    {
        var userId = GetUserId();
        var storefrontId = await GetStorefrontIdByUserIdAsync(userId);

        if (!ModelState.IsValid)
        {
            var availableBalance = await earningsService.GetAvailableBalanceAsync(storefrontId);
            ViewData["AvailableBalance"] = availableBalance;
            ViewData["StorefrontId"] = storefrontId;
            return View(CreateView, model);
        }

        try
        {
            var dto = new CreatePayoutDto
            {
                StorefrontId = storefrontId,
                Amount = model.Amount,
                Method = model.Method
            };

            await payoutService.CreatePayoutAsync(dto);
            TempData["SuccessMessage"] = "Payout request submitted.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var availableBalance = await earningsService.GetAvailableBalanceAsync(storefrontId);
            ViewData["AvailableBalance"] = availableBalance;
            ViewData["StorefrontId"] = storefrontId;
            return View(CreateView, model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var storefrontId = await GetStorefrontIdByUserIdAsync(userId);

        var payouts = await payoutService.GetPayoutsByStorefrontAsync(storefrontId);

        var viewModels = payouts.Select(p => new PayoutViewModel
        {
            Id = p.Id,
            Amount = p.Amount,
            Method = p.Method,
            Status = p.Status,
            Reference = p.Reference,
            RequestedAt = p.RequestedAt,
            ProcessedAt = p.ProcessedAt,
            Notes = p.Notes,
            CreatedAt = p.CreatedAt
        }).ToList();

        return View(IndexView, viewModels);
    }

    private async Task<int> GetStorefrontIdByUserIdAsync(Guid userId)
    {
        var storefronts = await storefrontRepository.GetAllAsync();
        var sf = storefronts.FirstOrDefault(s => s.SellerUserId == userId);
        if (sf == null)
            throw new UnauthorizedAccessException("No storefront found for this user.");

        return sf.Id;
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
