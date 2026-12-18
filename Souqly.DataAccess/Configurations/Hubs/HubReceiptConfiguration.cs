using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubReceiptConfiguration : IEntityTypeConfiguration<HubReceipt>
{
    public void Configure(EntityTypeBuilder<HubReceipt> builder)
    {
        builder.ToTable("HubReceipts", table => table.HasCheckConstraint("CK_HubReceipts_ReceivedItemCount_NonNegative", "[ReceivedItemCount] IS NULL OR [ReceivedItemCount] >= 0"));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.SellerOrderId).IsUnique();
        builder.HasIndex(x => new { x.Status, x.AdminDecision, x.ReplacementDeadline });
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.AdminDecision).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.CheckResult).HasMaxLength(20);
        builder.Property(x => x.CheckReason).HasMaxLength(500);
        builder.Property(x => x.DecisionReason).HasMaxLength(500);
        builder.HasOne(x => x.SellerOrder).WithOne().HasForeignKey<HubReceipt>(x => x.SellerOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Hub).WithMany(x => x.Receipts).HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReceivedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CheckedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DecidedByAdminId).OnDelete(DeleteBehavior.Restrict); 
        builder.HasMany(x => x.Photos).WithOne(x => x.HubReceipt).HasForeignKey(x => x.HubReceiptId).OnDelete(DeleteBehavior.Cascade);
        
        builder.HasMany(x => x.StatusHistory).WithOne(x => x.HubReceipt).HasForeignKey(x => x.HubReceiptId).OnDelete(DeleteBehavior.Cascade);
    }
}
