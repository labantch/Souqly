using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;
using Souqly.Domain.Enums;

namespace Souqly.Presentation.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
[Route("admin")]
public class DashboardController : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Dashboard/Index.cshtml";

    // Placeholder only: no settlements service exists in the solution yet.
    private const int SampleSettlementsDue = 4;

    private readonly IProductService _productService;
    private readonly ISellerApplicationService _sellerApplications;
    private readonly IHubAdminService _hubAdmin;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IProductService productService,
        ISellerApplicationService sellerApplications,
        IHubAdminService hubAdmin,
        UserManager<ApplicationUser> users,
        ILogger<DashboardController> logger)
    {
        _productService = productService;
        _sellerApplications = sellerApplications;
        _hubAdmin = hubAdmin;
        _users = users;
        _logger = logger;
    }

    [HttpGet("")]
    [HttpGet("dashboard")]
    public async Task<IActionResult> Index()
    {
        var pendingProducts = await _productService.GetPendingApprovalAsync();

        int pendingSellersCount;
        try
        {
            var pendingSellers = await _sellerApplications.GetByStatusAsync(SellerApplicationStatus.Pending);
            pendingSellersCount = pendingSellers?.Count ?? 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load pending seller applications for the admin dashboard.");
            pendingSellersCount = 0;
        }

        int openExceptionsCount;
        try
        {
            var openExceptions = await _hubAdmin.GetOpenExceptionsAsync();
            openExceptionsCount = openExceptions?.Count ?? 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load open hub exceptions for the admin dashboard.");
            openExceptionsCount = 0;
        }

        ViewBag.PendingProductsCount = pendingProducts?.Count() ?? 0;
        ViewBag.PendingSellersCount = pendingSellersCount;
        ViewBag.OpenExceptionsCount = openExceptionsCount;
        ViewBag.SampleSettlementsDue = SampleSettlementsDue;
        ViewBag.AdminDisplayName = await ResolveDisplayNameAsync();

        return View(IndexView);
    }

    private async Task<string> ResolveDisplayNameAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (!string.IsNullOrWhiteSpace(user?.FullName))
            return user.FullName.Trim();

        var claimName = User.FindFirstValue("FullName") ?? User.FindFirstValue(ClaimTypes.GivenName);
        if (!string.IsNullOrWhiteSpace(claimName))
            return claimName.Trim();

        return "Administrator";
    }
}
