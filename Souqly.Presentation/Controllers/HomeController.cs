
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Catalog;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Entities.Catalog;
using Souqly.Presentation.Models;

namespace Souqly.Presentation.Controllers;

public class HomeController : Controller
{
    private readonly ICatalogDiscoveryService _catalogDiscoveryService;
    private readonly IGenericRepository<Storefront, int> _storefrontRepository;

    public HomeController(
        ICatalogDiscoveryService catalogDiscoveryService,
        IGenericRepository<Storefront, int> storefrontRepository)
    {
        _catalogDiscoveryService = catalogDiscoveryService;
        _storefrontRepository = storefrontRepository;
    }

    public async Task<IActionResult> Index()
    {
        var featuredProducts = await _catalogDiscoveryService.SearchProductsAsync(
            new ProductFilterDto
            {
                Page = 1,
                PageSize = 8,
                SortBy = "newest"
            });

        var storefronts = (await _storefrontRepository.GetAllAsync())
            .Where(s => !s.IsDeleted && s.Status == "Approved")
            .OrderByDescending(s => s.CreatedAt)
            .Take(4)
            .Select(s => new
            {
                s.Id,
                Name = s.NameEn ?? s.NameAr,
                Bio = s.DescriptionEn ?? s.DescriptionAr ?? string.Empty,
                Img = s.LogoPath ?? s.BannerPath ?? string.Empty
            })
            .ToList();

        ViewBag.FeaturedStores = storefronts;

        return View(featuredProducts.Items);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
