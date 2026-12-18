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
    public async Task<IActionResult> Index(int page = 1, string? q = null)
    {
        if (page < 1) page = 1;

        var isArabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        var approved = (await _storefrontRepository.GetAllAsync())
            .Where(s => !s.IsDeleted && s.Status == "Approved")
            .OrderByDescending(s => s.CreatedAt)
            .ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            approved = approved
                .Where(s => (s.NameEn ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)
                         || (s.NameAr ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)
                         || (s.DescriptionEn ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)
                         || (s.DescriptionAr ?? "").Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var totalCount = approved.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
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
                Banner = s.BannerPath ?? s.LogoPath ?? string.Empty,
                Cat = string.Empty,
                City = string.Empty,
                Rating = string.Empty
            })
            .ToList();

        ViewData["Page"] = page;
        ViewData["TotalPages"] = totalPages;
        ViewData["TotalCount"] = totalCount;
        ViewData["Query"] = q ?? string.Empty;

        return View("~/Views/Workshops/Index.cshtml", items);
    }
}
