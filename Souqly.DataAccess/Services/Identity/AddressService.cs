using Microsoft.EntityFrameworkCore;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Identity;

namespace Souqly.DataAccess.Services.Identity;

public sealed class GovernorateService(SouqlyDbContext db) : IGovernorateService
{
    public async Task<IReadOnlyList<GovernorateDto>> GetActiveAsync(CancellationToken ct = default) =>
        await db.Governorates.AsNoTracking().Where(g => g.IsActive).OrderBy(g => g.Id)
            .Select(g => new GovernorateDto(g.Id, g.Name, g.NameAr)).ToListAsync(ct);
}

public sealed class AddressService(SouqlyDbContext db) : IAddressService
{
    private IQueryable<AddressDto> Query(Guid userId) =>
        db.Addresses.AsNoTracking().Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.Id)
            .Select(a => new AddressDto
            {
                Id = a.Id, GovernorateId = a.GovernorateId, GovernorateNameEn = a.Governorate.Name,
                GovernorateNameAr = a.Governorate.NameAr, City = a.City, Street = a.Street,
                Building = a.Building, Notes = a.Notes, Phone = a.Phone, IsDefault = a.IsDefault
            });

    public async Task<IReadOnlyList<AddressDto>> GetAllAsync(Guid userId, CancellationToken ct = default) =>
        await Query(userId).ToListAsync(ct);

    public async Task<AddressDto?> GetAsync(Guid userId, int addressId, CancellationToken ct = default) =>
        (await GetAllAsync(userId, ct)).FirstOrDefault(a => a.Id == addressId);

    public async Task<AddressDto?> GetDefaultAsync(Guid userId, CancellationToken ct = default) =>
        (await GetAllAsync(userId, ct)).FirstOrDefault(a => a.IsDefault);

    public async Task SaveAsync(Guid userId, AddressDto input, CancellationToken ct = default)
    {
        if (!await db.Governorates.AnyAsync(g => g.Id == input.GovernorateId && g.IsActive, ct))
            throw new IdentityRuleException("Unknown governorate.|محافظة غير معروفة.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var all = await db.Addresses.Where(a => a.UserId == userId).ToListAsync(ct);
        Address address;
        if (input.Id == 0)
        {
            address = new Address { UserId = userId };
            db.Addresses.Add(address);
        }
        else
        {
            address = all.FirstOrDefault(a => a.Id == input.Id) ?? throw new KeyNotFoundException("Address not found.");
        }

        address.GovernorateId = input.GovernorateId;
        address.City = input.City.Trim();
        address.Street = input.Street.Trim();
        address.Building = input.Building.Trim();
        address.Notes = input.Notes?.Trim();
        address.Phone = input.Phone?.Trim();

        var others = all.Where(a => a != address).ToList();
        var makeDefault = IdentityRules.ShouldBeDefault(input.IsDefault, others.Any(a => a.IsDefault));
        if (makeDefault)
        {
            // Clear the old default first so the unique index is never violated.
            foreach (var other in others) other.IsDefault = false;
            address.IsDefault = false;
            await db.SaveChangesAsync(ct);
        }
        address.IsDefault = makeDefault;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task SetDefaultAsync(Guid userId, int addressId, CancellationToken ct = default)
    {
        var current = await GetAsync(userId, addressId, ct) ?? throw new KeyNotFoundException("Address not found.");
        await SaveAsync(userId, current with { IsDefault = true }, ct);
    }

    public async Task DeleteAsync(Guid userId, int addressId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var address = await db.Addresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Address not found.");
        db.Addresses.Remove(address);
        await db.SaveChangesAsync(ct);
        if (address.IsDefault)
        {
            var next = await db.Addresses.Where(a => a.UserId == userId).OrderByDescending(a => a.Id).FirstOrDefaultAsync(ct);
            if (next is not null)
            {
                next.IsDefault = true;
                await db.SaveChangesAsync(ct);
            }
        }
        await transaction.CommitAsync(ct);
    }
}
