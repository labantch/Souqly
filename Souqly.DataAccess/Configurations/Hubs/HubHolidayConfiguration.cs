using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubHolidayConfiguration : IEntityTypeConfiguration<HubHoliday>
{
    public void Configure(EntityTypeBuilder<HubHoliday> builder)
    {
        builder.ToTable("HubHolidays");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => new { x.HubId, x.Date }).IsUnique();
        builder.HasOne(x => x.Hub).WithMany(x => x.Holidays).HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Cascade);
    }
}
