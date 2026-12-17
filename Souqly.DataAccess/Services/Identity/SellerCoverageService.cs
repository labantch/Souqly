using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Services.Identity;

public sealed class SellerCoverageService(SouqlyDbContext db) : ISellerCoverageService
{
    private Task<int?> StorefrontIdAsync(Guid sellerUserId, CancellationToken ct) =>
        db.Storefronts.Where(s => s.SellerUserId == sellerUserId && !s.IsDeleted)
            .Select(s => (int?)s.Id).FirstOrDefaultAsync(ct);

    public async Task<SellerCoverageDto?> GetForSellerAsync(Guid sellerUserId, CancellationToken ct = default)
    {
        if (await StorefrontIdAsync(sellerUserId, ct) is not { } storefrontId) return null;
        var ids = await db.SellerGovernorates.Where(c => c.StorefrontId == storefrontId)
            .Select(c => c.GovernorateId).ToListAsync(ct);
        return new SellerCoverageDto(storefrontId, ids);
    }

    public async Task SaveAsync(Guid sellerUserId, IReadOnlyCollection<int> governorateIds, CancellationToken ct = default)
    {
        var storefrontId = await StorefrontIdAsync(sellerUserId, ct)
            ?? throw new IdentityRuleException("Create your storefront first.|أنشئ متجرك أولاً.");
        var valid = (await db.Governorates.Where(g => g.IsActive).Select(g => g.Id).ToListAsync(ct)).ToHashSet();
        var wanted = IdentityRules.NormalizeCoverage(governorateIds, valid);
        var existing = await db.SellerGovernorates.Where(c => c.StorefrontId == storefrontId).ToListAsync(ct);

        db.SellerGovernorates.RemoveRange(existing.Where(c => !wanted.Contains(c.GovernorateId)));
        db.SellerGovernorates.AddRange(wanted.Except(existing.Select(c => c.GovernorateId))
            .Select(id => new SellerGovernorate { StorefrontId = storefrontId, GovernorateId = id }));
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> IsGovernorateCoveredAsync(int storefrontId, int governorateId, CancellationToken ct = default) =>
        db.SellerGovernorates.AnyAsync(c => c.StorefrontId == storefrontId && c.GovernorateId == governorateId, ct);
}
