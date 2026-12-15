using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubGovernorateAssignmentConfiguration : IEntityTypeConfiguration<HubGovernorateAssignment>
{
    public void Configure(EntityTypeBuilder<HubGovernorateAssignment> builder)
    {
        builder.ToTable("HubGovernorateAssignments");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.GovernorateId).IsUnique();
        builder.HasOne(x => x.Hub).WithMany(x => x.GovernorateAssignments).HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Governorate).WithMany().HasForeignKey(x => x.GovernorateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(
            new HubGovernorateAssignment { Id = 1, HubId = 1, GovernorateId = 1 },
            new HubGovernorateAssignment { Id = 2, HubId = 1, GovernorateId = 2 },
            new HubGovernorateAssignment { Id = 3, HubId = 1, GovernorateId = 3 },
            new HubGovernorateAssignment { Id = 4, HubId = 2, GovernorateId = 4 });
    }
}
