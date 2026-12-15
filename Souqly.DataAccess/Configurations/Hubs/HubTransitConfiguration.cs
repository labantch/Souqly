using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubTransitConfiguration : IEntityTypeConfiguration<HubTransit>
{
    public void Configure(EntityTypeBuilder<HubTransit> builder)
    {
        builder.ToTable("HubTransits", table => table.HasCheckConstraint("CK_HubTransits_NonNegativeDays", "[InboundDays] >= 0 AND [OutboundDays] >= 0"));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.HubId, x.GovernorateId }).IsUnique();
        builder.HasOne(x => x.Hub).WithMany(x => x.Transits).HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Governorate).WithMany().HasForeignKey(x => x.GovernorateId).OnDelete(DeleteBehavior.Restrict);
    }
}
