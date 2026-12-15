using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Platform;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Platform;

internal sealed class AIUsageConfiguration : IEntityTypeConfiguration<AIUsage>
{
    public void Configure(EntityTypeBuilder<AIUsage> builder)
    {
        builder.ToTable("AIUsage", table => table.HasCheckConstraint("CK_AIUsage_Count_NonNegative", "[Count] >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Feature).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.Date, x.Feature });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}
