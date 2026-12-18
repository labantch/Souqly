using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Catalog;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Presentation.Models;

namespace Souqly.Presentation.Controllers;

public class HomeController : Controller
{
    private readonly ICatalogDiscoveryService _catalogDiscoveryService;

    public HomeController(ICatalogDiscoveryService catalogDiscoveryService)
    {
        _catalogDiscoveryService = catalogDiscoveryService;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _catalogDiscoveryService.SearchProductsAsync(new ProductFilterDto
        {
            SortBy = "newest",
            Page = 1,
            PageSize = 8
        });

        return View(result.Items);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}