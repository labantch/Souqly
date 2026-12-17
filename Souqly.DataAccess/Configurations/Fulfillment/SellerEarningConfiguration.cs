using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class SellerEarningConfiguration : IEntityTypeConfiguration<SellerEarning>
    {
        public void Configure(EntityTypeBuilder<SellerEarning> builder)
        {
            builder.HasOne(e => e.Storefront)
                   .WithMany()
                   .HasForeignKey(e => e.StorefrontId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.SellerOrder)
                   .WithMany()
                   .HasForeignKey(e => e.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.OrderItem)
                   .WithMany()
                   .HasForeignKey(e => e.OrderItemId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.Payout)
                   .WithMany()
                   .HasForeignKey(e => e.PayoutId)
                   .OnDelete(DeleteBehavior.SetNull);

            builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(e => e.GrossAmount).HasPrecision(18, 2);
            builder.Property(e => e.CommissionRate).HasPrecision(5, 4);
            builder.Property(e => e.CommissionAmount).HasPrecision(18, 2);
            builder.Property(e => e.NetAmount).HasPrecision(18, 2);

            builder.HasIndex(e => new { e.StorefrontId, e.Status });
            builder.HasIndex(e => new { e.SellerOrderId, e.OrderItemId }).IsUnique();
        }
    }
}