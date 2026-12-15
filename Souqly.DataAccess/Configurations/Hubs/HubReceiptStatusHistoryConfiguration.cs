using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubReceiptStatusHistoryConfiguration : IEntityTypeConfiguration<HubReceiptStatusHistory>
{
    public void Configure(EntityTypeBuilder<HubReceiptStatusHistory> builder)
    {
        builder.ToTable("HubReceiptStatusHistory");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasIndex(x => new { x.HubReceiptId, x.At });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
