using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class RefundConfiguration : IEntityTypeConfiguration<Refund>
    {
        public void Configure(EntityTypeBuilder<Refund> builder)
        {
            builder.HasOne(r => r.Payment)
                   .WithMany(p => p.Refunds)
                   .HasForeignKey(r => r.PaymentId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.SellerOrder)
                   .WithMany()
                   .HasForeignKey(r => r.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(r => r.Amount).HasPrecision(18, 2);
            builder.Property(r => r.Reason).HasMaxLength(500);
            builder.Property(r => r.AdminNote).HasMaxLength(1000);
            builder.Property(r => r.GatewayRefundId).HasMaxLength(100);

            builder.HasIndex(r => new { r.PaymentId, r.Status });
            builder.HasIndex(r => new { r.SellerOrderId, r.Status });
        }
    }
}