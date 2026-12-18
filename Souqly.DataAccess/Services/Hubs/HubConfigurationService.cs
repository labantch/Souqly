using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Repositories;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Services.Hubs;

public sealed class HubConfigurationService(
    SouqlyDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IAuditLogService audit) : IHubConfigurationService
{
    private static readonly string[] ValidDays = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];

    public async Task<IReadOnlyList<HubConfigurationDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Hubs.AsNoTracking().OrderBy(hub => hub.Name)
            .Select(hub => new HubConfigurationDto
            {
                Id = hub.Id, Code = hub.Code, Name = hub.Name,
                GovernorateId = hub.GovernorateId, GovernorateName = hub.Governorate.Name,
                Address = hub.Address, Phone = hub.Phone, HandlingDays = hub.HandlingDays,
                WorkingDays = hub.WorkingDays, ClosedDays = hub.ClosedDays, IsActive = hub.IsActive
            }).ToListAsync(cancellationToken);

    public async Task<int?> GetActiveHubIdForGovernorateAsync(int governorateId, CancellationToken cancellationToken = default)
    {
        if (governorateId <= 0) return null;
        return await db.HubGovernorateAssignments.AsNoTracking()
            .Where(assignment => assignment.GovernorateId == governorateId && assignment.Hub.IsActive)
            .Select(assignment => (int?)assignment.HubId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<HubTransitDto?> GetTransitAsync(int hubId, int governorateId, CancellationToken cancellationToken = default)
    {
        if (hubId <= 0 || governorateId <= 0) return null;
        return await db.HubTransits.AsNoTracking()
            .Where(transit => transit.HubId == hubId && transit.GovernorateId == governorateId && transit.IsActive && transit.Hub.IsActive)
            .Select(transit => new HubTransitDto
            {
                Id = transit.Id, HubId = transit.HubId,
                GovernorateId = transit.GovernorateId, GovernorateName = transit.Governorate.Name,
                InboundDays = transit.InboundDays, OutboundDays = transit.OutboundDays, IsActive = transit.IsActive
            }).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<DateOnly>> GetHolidaysAsync(int hubId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (hubId <= 0 || to < from) throw new ArgumentException("A valid hub and date range are required.");
        var dates = await db.HubHolidays.AsNoTracking()
            .Where(holiday => holiday.HubId == hubId && holiday.Date >= from && holiday.Date <= to)
            .Select(holiday => holiday.Date).ToListAsync(cancellationToken);
        return dates.ToHashSet();
    }

    public async Task<int> SaveAsync(Guid adminUserId, HubConfigurationDto request, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Hub code and name are required.");
        if (request.Code.Trim().Length > 20 || request.Name.Trim().Length > 150)
            throw new ArgumentException("Hub code or name exceeds the allowed length.");
        if (request.HandlingDays < 0) throw new ArgumentOutOfRangeException(nameof(request.HandlingDays));
        if (!await db.Set<Governorate>().AnyAsync(governorate => governorate.Id == request.GovernorateId, cancellationToken))
            throw new KeyNotFoundException("Governorate not found.");

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Hubs.AnyAsync(hub => hub.Code == code && hub.Id != request.Id, cancellationToken))
            throw new InvalidOperationException("A hub with this code already exists.");

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            Hub hub;
            if (request.Id == 0)
            {
                hub = new Hub { Code = code };
                db.Hubs.Add(hub);
            }
            else
            {
                hub = await db.Hubs.SingleOrDefaultAsync(item => item.Id == request.Id, cancellationToken)
                    ?? throw new KeyNotFoundException("Hub not found.");
            }
        var hubId = 0;
        await TransactionHelper.ExecuteInTransactionAsync(db, async () =>
        {
            Hub hub;
            if (request.Id == 0)
            {
                hub = new Hub { Code = code };
                db.Hubs.Add(hub);
            }
            else
            {
                hub = await db.Hubs.SingleOrDefaultAsync(item => item.Id == request.Id, cancellationToken)
                    ?? throw new KeyNotFoundException("Hub not found.");
            }

            hub.Code = code;
            hub.Name = request.Name.Trim();
            hub.GovernorateId = request.GovernorateId;
            hub.Address = NormalizeOptional(request.Address, 300);
            hub.Phone = NormalizeOptional(request.Phone, 20);
            hub.HandlingDays = request.HandlingDays;
            hub.WorkingDays = NormalizeDays(request.WorkingDays, allowEmpty: false);
            hub.ClosedDays = NormalizeDays(request.ClosedDays, allowEmpty: true);
            var effectiveWorkingDays = hub.WorkingDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Except(hub.ClosedDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);
            if (!effectiveWorkingDays.Any())
                throw new ArgumentException("At least one configured working day must remain open after closed days are applied.");
            hub.IsActive = request.IsActive;
            await db.SaveChangesAsync(cancellationToken);
            await audit.AddAsync(adminUserId, "HubConfigurationUpdated", "Hub", hub.Id.ToString(), $"Hub {hub.Code} configuration saved.", cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return hub.Id;
        });
            hub.Code = code;
            hub.Name = request.Name.Trim();
            hub.GovernorateId = request.GovernorateId;
            hub.Address = NormalizeOptional(request.Address, 300);
            hub.Phone = NormalizeOptional(request.Phone, 20);
            hub.HandlingDays = request.HandlingDays;
            hub.WorkingDays = NormalizeDays(request.WorkingDays, allowEmpty: false);
            hub.ClosedDays = NormalizeDays(request.ClosedDays, allowEmpty: true);
            var effectiveWorkingDays = hub.WorkingDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Except(hub.ClosedDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);
            if (!effectiveWorkingDays.Any())
                throw new ArgumentException("At least one configured working day must remain open after closed days are applied.");
            hub.IsActive = request.IsActive;
            await db.SaveChangesAsync(cancellationToken);
            await audit.AddAsync(adminUserId, "HubConfigurationUpdated", "Hub", hub.Id.ToString(), $"Hub {hub.Code} configuration saved.", cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            hubId = hub.Id;
        }, cancellationToken);
        return hubId;
    }

    public async Task SaveTransitAsync(Guid adminUserId, HubTransitDto request, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        if (request.HubId <= 0 || request.GovernorateId <= 0)
            throw new ArgumentException("Hub and governorate are required.");
        if (request.InboundDays < 0 || request.OutboundDays < 0)
            throw new ArgumentOutOfRangeException(nameof(request.InboundDays), "Transit days cannot be negative.");
        if (!await db.Hubs.AnyAsync(hub => hub.Id == request.HubId && hub.IsActive, cancellationToken))
            throw new KeyNotFoundException("Active hub not found.");
        if (!await db.Set<Governorate>().AnyAsync(governorate => governorate.Id == request.GovernorateId, cancellationToken))
            throw new KeyNotFoundException("Governorate not found.");

        var transit = await db.HubTransits.SingleOrDefaultAsync(
            item => item.HubId == request.HubId && item.GovernorateId == request.GovernorateId, cancellationToken);
        if (transit is null)
        {
            transit = new HubTransit { HubId = request.HubId, GovernorateId = request.GovernorateId };
            db.HubTransits.Add(transit);
        }
        transit.InboundDays = request.InboundDays;
        transit.OutboundDays = request.OutboundDays;
        transit.IsActive = request.IsActive;
        await audit.AddAsync(adminUserId, "HubTransitUpdated", "HubTransit", $"{request.HubId}:{request.GovernorateId}",
            $"InboundDays={request.InboundDays}; OutboundDays={request.OutboundDays}; Active={request.IsActive}.", cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignGovernorateAsync(Guid adminUserId, HubGovernorateAssignmentDto request, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        if (request.HubId <= 0 || request.GovernorateId <= 0)
            throw new ArgumentException("Hub and governorate are required.");
        if (!await db.Hubs.AnyAsync(hub => hub.Id == request.HubId && hub.IsActive, cancellationToken))
            throw new KeyNotFoundException("Active hub not found.");
        if (!await db.Set<Governorate>().AnyAsync(governorate => governorate.Id == request.GovernorateId, cancellationToken))
            throw new KeyNotFoundException("Governorate not found.");

        var assignment = await db.HubGovernorateAssignments.SingleOrDefaultAsync(
            item => item.GovernorateId == request.GovernorateId, cancellationToken);
        if (assignment is null)
            db.HubGovernorateAssignments.Add(new HubGovernorateAssignment { HubId = request.HubId, GovernorateId = request.GovernorateId });
        else
            assignment.HubId = request.HubId;
        await audit.AddAsync(adminUserId, "HubGovernorateAssigned", "HubGovernorateAssignment", request.GovernorateId.ToString(),
            $"Governorate assigned to hub {request.HubId}.", cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddHolidayAsync(Guid adminUserId, HubHolidayDto request, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        if (request.HubId <= 0 || string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Hub and holiday name are required.");
        if (request.Name.Trim().Length > 120) throw new ArgumentException("Holiday name is too long.");
        if (!await db.Hubs.AnyAsync(hub => hub.Id == request.HubId, cancellationToken))
            throw new KeyNotFoundException("Hub not found.");
        if (await db.HubHolidays.AnyAsync(holiday => holiday.HubId == request.HubId && holiday.Date == request.Date, cancellationToken))
            throw new InvalidOperationException("A holiday is already registered for this hub and date.");
        db.HubHolidays.Add(new HubHoliday { HubId = request.HubId, Date = request.Date, Name = request.Name.Trim() });
        await audit.AddAsync(adminUserId, "HubHolidayAdded", "HubHoliday", $"{request.HubId}:{request.Date:yyyy-MM-dd}",
            request.Name.Trim(), cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignStaffAsync(Guid adminUserId, HubStaffAssignmentDto request, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        if (request.UserId == Guid.Empty) throw new ArgumentException("A valid user id is required.");
        if (!await db.Hubs.AnyAsync(hub => hub.Id == request.HubId && hub.IsActive, cancellationToken))
            throw new KeyNotFoundException("Active hub not found.");
        var user = await userManager.FindByIdAsync(request.UserId.ToString())
            ?? throw new KeyNotFoundException("Application user not found.");

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            const string roleName = "HubStaff";
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
            if (!await userManager.IsInRoleAsync(user, roleName))
            {
                var addRoleResult = await userManager.AddToRoleAsync(user, roleName);
                if (!addRoleResult.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", addRoleResult.Errors.Select(error => error.Description)));
            }
        await TransactionHelper.ExecuteInTransactionAsync(db, async () =>
        {
            const string roleName = "HubStaff";
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
            if (!await userManager.IsInRoleAsync(user, roleName))
            {
                var addRoleResult = await userManager.AddToRoleAsync(user, roleName);
                if (!addRoleResult.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", addRoleResult.Errors.Select(error => error.Description)));
            }

            var staff = await db.HubStaff.SingleOrDefaultAsync(item => item.UserId == request.UserId, cancellationToken);
            if (staff is null)
            {
                staff = new HubStaff { UserId = request.UserId };
                db.HubStaff.Add(staff);
            }
            staff.HubId = request.HubId;
            staff.IsActive = request.IsActive;
            await audit.AddAsync(adminUserId, "HubStaffAssigned", "HubStaff", request.UserId.ToString(),
                $"Assigned to hub {request.HubId}; Active={request.IsActive}.", cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
            var staff = await db.HubStaff.SingleOrDefaultAsync(item => item.UserId == request.UserId, cancellationToken);
            if (staff is null)
            {
                staff = new HubStaff { UserId = request.UserId };
                db.HubStaff.Add(staff);
            }
            staff.HubId = request.HubId;
            staff.IsActive = request.IsActive;
            await audit.AddAsync(adminUserId, "HubStaffAssigned", "HubStaff", request.UserId.ToString(),
                $"Assigned to hub {request.HubId}; Active={request.IsActive}.", cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    private static string NormalizeDays(string? value, bool allowEmpty)
    {
        var tokens = (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var invalid = tokens.Where(day => !ValidDays.Contains(day, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (invalid.Length > 0) throw new ArgumentException($"Invalid day name(s): {string.Join(", ", invalid)}.");
        var selected = tokens.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (!allowEmpty && selected.Length == 0)
            throw new ArgumentException("At least one working day must be selected.");
        return string.Join(',', selected);
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength) throw new ArgumentException($"Value cannot exceed {maxLength} characters.");
        return trimmed;
    }
}
