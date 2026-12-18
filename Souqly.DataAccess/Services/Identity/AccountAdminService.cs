using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services.Identity;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Repositories;
using Souqly.Domain.Constants;
using Souqly.Domain.Entities.Identity;

namespace Souqly.DataAccess.Services.Identity;

public sealed class AccountAdminService(
    SouqlyDbContext db,
    UserManager<ApplicationUser> users,
    IHubConfigurationService hubs,
    IAuditLogService audit) : IAccountAdminService
{
    private const int PageSize = 20;

    public async Task<UserPageDto> SearchAsync(string? query, string? role, int page, CancellationToken ct = default)
    {
        var source = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            source = source.Where(u => u.FullName.Contains(term) || u.Email!.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(role))
            source = source.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
                db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));

        var totalPages = Math.Max(1, (int)Math.Ceiling(await source.CountAsync(ct) / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var rows = await source.OrderByDescending(u => u.CreatedAt).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        var list = new List<UserSummaryDto>();
        foreach (var u in rows)
            list.Add(new UserSummaryDto(u.Id, u.FullName, u.Email ?? "", u.PhoneNumber, u.IsSuspended,
                (await users.GetRolesAsync(u)).ToList()));
        return new UserPageDto(list, page, totalPages);
    }

    public async Task SetSuspendedAsync(Guid adminId, Guid userId, bool suspended, string? reason, CancellationToken ct = default)
    {
        IdentityRules.EnsureCanChangeSuspension(adminId, userId, suspended, reason);
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var user = await users.FindByIdAsync(userId.ToString()) ?? throw new KeyNotFoundException("User not found.");
            user.IsSuspended = suspended;
            // Changing the stamp signs the user out of existing sessions.
            var result = await users.UpdateSecurityStampAsync(user);
            if (!result.Succeeded)
                throw new IdentityRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
        await TransactionHelper.ExecuteInTransactionAsync(db, async () =>
        {
            var user = await users.FindByIdAsync(userId.ToString()) ?? throw new KeyNotFoundException("User not found.");
            user.IsSuspended = suspended;
            // Changing the stamp signs the user out of existing sessions.
            var result = await users.UpdateSecurityStampAsync(user);
            if (!result.Succeeded)
                throw new IdentityRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));

            var provider = await db.DeliveryProviders.FirstOrDefaultAsync(p => p.Name == user.FullName, ct);
            if (provider is not null) provider.IsActive = !suspended;
            var staff = await db.HubStaff.FirstOrDefaultAsync(s => s.UserId == userId, ct);
            if (staff is not null) staff.IsActive = !suspended;

            await audit.AddAsync(adminId, suspended ? "UserSuspended" : "UserReactivated", "ApplicationUser",
                userId.ToString(), reason, cancellationToken: ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });
            await audit.AddAsync(adminId, suspended ? "UserSuspended" : "UserReactivated", "ApplicationUser",
                userId.ToString(), reason, cancellationToken: ct);
            await db.SaveChangesAsync(ct);
        }, ct);
    }

    public async Task<IReadOnlyList<HubOptionDto>> GetActiveHubsAsync(CancellationToken ct = default) =>
        await db.Hubs.AsNoTracking().Where(h => h.IsActive).OrderBy(h => h.Id)
            .Select(h => new HubOptionDto(h.Id, h.Name)).ToListAsync(ct);

    public async Task CreateStaffAsync(Guid adminId, CreateStaffDto request, CancellationToken ct = default)
    {
        IdentityRules.EnsureValidStaff(request.Role, request.HubId);
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = request.Email.Trim(), Email = request.Email.Trim(),
            FullName = request.FullName.Trim(), PhoneNumber = request.Phone?.Trim(), EmailConfirmed = true
        };

        if (request.Role == AppRoles.DeliveryProvider)
        {
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(ct);
                await CreateUserAsync(user, request.Password);
                Check(await users.AddToRoleAsync(user, AppRoles.DeliveryProvider));
                db.DeliveryProviders.Add(new DeliveryProvider { Name = user.FullName });
                await audit.AddAsync(adminId, "DeliveryProviderCreated", "ApplicationUser", user.Id.ToString(), cancellationToken: ct);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });
            await TransactionHelper.ExecuteInTransactionAsync(db, async () =>
            {
                await CreateUserAsync(user, request.Password);
                Check(await users.AddToRoleAsync(user, AppRoles.DeliveryProvider));
                db.DeliveryProviders.Add(new DeliveryProvider { Name = user.FullName });
                await audit.AddAsync(adminId, "DeliveryProviderCreated", "ApplicationUser", user.Id.ToString(), cancellationToken: ct);
                await db.SaveChangesAsync(ct);
            }, ct);
            return;
        }

        await CreateUserAsync(user, request.Password);
        try
        {
            // The Hubs module owns HubStaff: it adds the role, the single-hub link and the audit entry.
            await hubs.AssignStaffAsync(adminId,
                new HubStaffAssignmentDto { UserId = user.Id, HubId = request.HubId!.Value, IsActive = true }, ct);
        }
        catch
        {
            db.ChangeTracker.Clear();
            var orphan = await users.FindByIdAsync(user.Id.ToString());
            if (orphan is not null) await users.DeleteAsync(orphan);
            throw;
        }
    }

    private async Task CreateUserAsync(ApplicationUser user, string password) => Check(await users.CreateAsync(user, password));

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new IdentityRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
