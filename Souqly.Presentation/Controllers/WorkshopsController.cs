using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Presentation.Controllers;

/// <summary>
/// Public listing of approved workshops (storefronts). Backs the "Workshops"
/// navigation link that the existing <c>Views/Workshops/Index.cshtml</c> renders.
/// </summary>
public class WorkshopsController : Controller
{
    private const int PageSize = 12;

    private readonly IGenericRepository<Storefront, int> _storefrontRepository;

    public WorkshopsController(IGenericRepository<Storefront, int> storefrontRepository)
    {
        _storefrontRepository = storefrontRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        if (page < 1) page = 1;

        var isArabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        var approved = (await _storefrontRepository.GetAllAsync())
            .Where(s => !s.IsDeleted && s.Status == "Approved")
            .OrderByDescending(s => s.CreatedAt)
            .ToList();

        var totalPages = Math.Max(1, (int)Math.Ceiling(approved.Count / (double)PageSize));
        if (page > totalPages) page = totalPages;

        var items = approved
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(s => (dynamic)new
            {
                Id = s.Id.ToString(),
                Name = (isArabic ? s.NameAr : s.NameEn) ?? s.NameEn ?? s.NameAr ?? "Workshop",
                Bio = (isArabic ? s.DescriptionAr : s.DescriptionEn) ?? s.DescriptionEn ?? s.DescriptionAr ?? string.Empty,
                Img = s.LogoPath ?? s.BannerPath ?? string.Empty,
                Cat = string.Empty,
                City = string.Empty,
                Rating = string.Empty
            })
            .ToList();

        ViewData["Page"] = page;
        ViewData["TotalPages"] = totalPages;

        return View("~/Views/Workshops/Index.cshtml", items);
    }
}
