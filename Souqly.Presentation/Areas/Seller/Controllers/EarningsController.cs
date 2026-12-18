using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Catalog;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = Souqly.Domain.Constants.AppRoles.Seller)]
[Route("seller/earnings")]
public class EarningsController(
    IEarningsService earningsService,
    IGenericRepository<Storefront, int> storefrontRepository) : Controller
{
    private const string IndexView = "~/Views/Areas/Seller/Views/Earnings/Index.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var storefront = await storefrontRepository.GetAllAsync();
        var sf = storefront.FirstOrDefault(s => s.SellerUserId == userId);
        if (sf == null)
            throw new UnauthorizedAccessException("No storefront found for this user.");

        var storefrontId = sf.Id;

        var available = await earningsService.GetAvailableEarningsByStorefrontAsync(storefrontId);
        var pending = await earningsService.GetPendingEarningsByStorefrontAsync(storefrontId);

        var viewModel = new EarningsDashboardViewModel
        {
            StorefrontId = storefrontId,
            AvailableBalance = available.Sum(e => e.NetAmount),
            PendingBalance = pending.Sum(e => e.NetAmount),
            PaidBalance = 0,
            Earnings = available.Select(e => new SellerEarningViewModel
            {
                Id = e.Id,
                SellerOrderId = e.SellerOrderId,
                GrossAmount = e.GrossAmount,
                CommissionAmount = e.CommissionAmount,
                NetAmount = e.NetAmount,
                Status = e.Status,
                AvailableAt = e.AvailableAt,
                PaidAt = e.PaidAt,
                CreatedAt = e.CreatedAt
            }).Concat(pending.Select(e => new SellerEarningViewModel
            {
                Id = e.Id,
                SellerOrderId = e.SellerOrderId,
                GrossAmount = e.GrossAmount,
                CommissionAmount = e.CommissionAmount,
                NetAmount = e.NetAmount,
                Status = e.Status,
                AvailableAt = e.AvailableAt,
                PaidAt = e.PaidAt,
                CreatedAt = e.CreatedAt
            })).ToList()
        };

        return View(IndexView, viewModel);
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
