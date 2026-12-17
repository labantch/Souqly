using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class DisputeConfiguration : IEntityTypeConfiguration<Dispute>
    {
        public void Configure(EntityTypeBuilder<Dispute> builder)
        {
            builder.HasOne(d => d.SellerOrder)
                   .WithMany()
                   .HasForeignKey(d => d.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.OrderItem)
                   .WithMany()
                   .HasForeignKey(d => d.OrderItemId)
                   .OnDelete(DeleteBehavior.SetNull);

            builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(d => d.Reason).HasMaxLength(200);
            builder.Property(d => d.Description).HasMaxLength(2000);
            builder.Property(d => d.EvidenceJson).HasMaxLength(4000);
            builder.Property(d => d.Resolution).HasMaxLength(2000);

            builder.HasIndex(d => new { d.SellerOrderId, d.Status });
            builder.HasIndex(d => new { d.UserId, d.Status });
        }
    }
}