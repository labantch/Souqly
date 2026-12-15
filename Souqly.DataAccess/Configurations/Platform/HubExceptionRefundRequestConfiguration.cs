using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Platform;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Entities.Hubs;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Platform;

internal sealed class HubExceptionRefundRequestConfiguration : IEntityTypeConfiguration<HubExceptionRefundRequest>
{
    public void Configure(EntityTypeBuilder<HubExceptionRefundRequest> builder)
    {
        builder.ToTable("HubExceptionRefundRequests");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.SellerOrderId).IsUnique();
        builder.Property(x => x.RefundPolicy).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.HasOne<SellerOrder>().WithMany().HasForeignKey(x => x.SellerOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HubReceipt>().WithMany().HasForeignKey(x => x.HubReceiptId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RequestedByAdminId).OnDelete(DeleteBehavior.SetNull);
    }
}
