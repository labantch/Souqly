using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services.Identity;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Services.Identity;

public sealed class SellerApplicationService(
    SouqlyDbContext db,
    UserManager<ApplicationUser> users,
    IAuditLogService audit,
    INotificationService notifications,
    ILogger<SellerApplicationService> logger) : ISellerApplicationService
{
    private async Task<IReadOnlyList<SellerApplicationDto>> ProjectAsync(IQueryable<SellerApplication> source, CancellationToken ct)
    {
        var rows = await source.AsNoTracking().ToListAsync(ct);
        var ids = rows.Select(r => r.UserId).Distinct().ToList();
        var people = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, ct);
        return rows.Select(r => new SellerApplicationDto(
            r.Id, r.UserId, people.GetValueOrDefault(r.UserId)?.FullName ?? "", people.GetValueOrDefault(r.UserId)?.Email ?? "",
            r.BusinessName, r.Description, r.Phone, r.NationalId, r.Location, r.NationalIdFrontPath, r.NationalIdBackPath, r.Status, r.DecisionReason, r.CreatedAt)).ToList();
    }

    public async Task<SellerApplicationDto?> GetLatestForUserAsync(Guid userId, CancellationToken ct = default) =>
        (await ProjectAsync(db.SellerApplications.Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Id).Take(1), ct)).FirstOrDefault();

    public Task<IReadOnlyList<SellerApplicationDto>> GetByStatusAsync(SellerApplicationStatus status, CancellationToken ct = default) =>
        ProjectAsync(db.SellerApplications.Where(a => a.Status == status).OrderBy(a => a.CreatedAt).Take(200), ct);

    public async Task SubmitAsync(Guid userId, string businessName, string description, string phone, string nationalId, string location, string nationalIdFrontPath, string nationalIdBackPath, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId.ToString()) ?? throw new KeyNotFoundException("User not found.");
        var latest = await GetLatestForUserAsync(userId, ct);
        IdentityRules.EnsureCanApply(await users.IsInRoleAsync(user, AppRoles.Seller), latest?.Status);

        db.SellerApplications.Add(new SellerApplication
        {
            UserId = userId,
            BusinessName = businessName.Trim(),
            Description = description.Trim(),
            Phone = phone.Trim(),
            NationalId = nationalId.Trim(),
            Location = location.Trim(),
            NationalIdFrontPath = nationalIdFrontPath,
            NationalIdBackPath = nationalIdBackPath
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task DecideAsync(Guid adminId, int applicationId, bool approve, string? reason, CancellationToken ct = default)
    {
        Guid applicantUserId = Guid.Empty;
        string? decisionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var application = await db.SellerApplications.FirstOrDefaultAsync(a => a.Id == applicationId, ct)
                ?? throw new KeyNotFoundException("Application not found.");

            application.Status = IdentityRules.Decide(application.Status, approve, reason);
            application.DecisionReason = decisionReason;
            application.ReviewedByAdminId = adminId;
            application.ReviewedAt = DateTime.UtcNow;

            if (approve)
            {
                var user = await users.FindByIdAsync(application.UserId.ToString())
                    ?? throw new KeyNotFoundException("User not found.");
                if (!await users.IsInRoleAsync(user, AppRoles.Seller))
                {
                    var result = await users.AddToRoleAsync(user, AppRoles.Seller);
                    if (!result.Succeeded)
                        throw new IdentityRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
                }

                var hasStorefront = await db.Storefronts.AnyAsync(s => s.SellerUserId == application.UserId && !s.IsDeleted, ct);
                if (!hasStorefront)
                {
                    var name = string.IsNullOrWhiteSpace(application.BusinessName) ? "My Workshop" : application.BusinessName.Trim();
                    if (name.Length > 150) name = name[..150];
                    db.Storefronts.Add(new Storefront
                    {
                        SellerUserId = application.UserId,
                        NameAr = name,
                        NameEn = name,
                        DescriptionAr = application.Description ?? string.Empty,
                        DescriptionEn = application.Description ?? string.Empty,
                        Status = "Approved",
                        AcceptsCustomRequests = false,
                        CreatedAt = DateTime.UtcNow,
                        IsDeleted = false
                    });
                }
            }

            await audit.AddAsync(adminId, approve ? "SellerApproved" : "SellerRejected", "SellerApplication",
                application.Id.ToString(), application.DecisionReason, cancellationToken: ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            applicantUserId = application.UserId;
        });

        // Outside the transaction: a notification failure must not undo the decision.
        try
        {
            if (applicantUserId != Guid.Empty)
            {
                await notifications.CreateAsync(applicantUserId,
                    approve ? "Seller application approved | تم قبول طلب البائع" : "Seller application rejected | تم رفض طلب البائع",
                    decisionReason ?? "Welcome to Souqly sellers. | أهلاً بك ضمن بائعي سوقلي.",
                    "SellerApplication", "/seller/onboarding", ct);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not notify user {UserId} about application {Id}.", applicantUserId, applicationId);
        }
    }
}
