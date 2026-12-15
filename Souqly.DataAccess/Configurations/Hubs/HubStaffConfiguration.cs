using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubStaffConfiguration : IEntityTypeConfiguration<HubStaff>
{
    public void Configure(EntityTypeBuilder<HubStaff> builder)
    {
        builder.ToTable("HubStaff");
        builder.HasKey(x => x.UserId);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<HubStaff>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Hub).WithMany(x => x.StaffMembers).HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.HubId);
    }
}
