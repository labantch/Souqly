using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubConfiguration : IEntityTypeConfiguration<Hub>
{
    public void Configure(EntityTypeBuilder<Hub> builder)
    {
        builder.ToTable("Hubs", table => table.HasCheckConstraint("CK_Hubs_HandlingDays_NonNegative", "[HandlingDays] >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.WorkingDays).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ClosedDays).HasMaxLength(50).IsRequired();
        builder.HasOne(x => x.Governorate).WithMany().HasForeignKey(x => x.GovernorateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(
            new Hub { Id = 1, Code = "GC", Name = "Greater Cairo Hub (Obour planned zone)", GovernorateId = 3, Address = null, Phone = null, HandlingDays = 1, WorkingDays = "Saturday,Sunday,Monday,Tuesday,Wednesday,Thursday", ClosedDays = "Friday", IsActive = true, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Hub { Id = 2, Code = "ALX", Name = "Alexandria Hub (Borg El Arab planned zone)", GovernorateId = 4, Address = null, Phone = null, HandlingDays = 1, WorkingDays = "Saturday,Sunday,Monday,Tuesday,Wednesday,Thursday", ClosedDays = "Friday", IsActive = true, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
    }
}
