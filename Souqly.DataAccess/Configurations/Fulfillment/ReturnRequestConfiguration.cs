using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
    {
        public void Configure(EntityTypeBuilder<ReturnRequest> builder)
        {
            builder.HasOne(r => r.SellerOrder)
                   .WithMany()
                   .HasForeignKey(r => r.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.OrderItem)
                   .WithMany()
                   .HasForeignKey(r => r.OrderItemId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.Shipment)
                   .WithMany(s => s.OriginalShipmentReturns)
                   .HasForeignKey(r => r.ShipmentId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.ReturnShipment)
                   .WithMany(s => s.ReturnShipments)
                   .HasForeignKey(r => r.ReturnShipmentId)
                   .OnDelete(DeleteBehavior.SetNull);

            builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(r => r.Reason).HasMaxLength(200);
            builder.Property(r => r.Description).HasMaxLength(2000);
            builder.Property(r => r.ImagesJson).HasMaxLength(4000);
            builder.Property(r => r.RejectionReason).HasMaxLength(500);
            builder.Property(r => r.RefundAmount).HasPrecision(18, 2);

            builder.HasIndex(r => new { r.SellerOrderId, r.Status });
            builder.HasIndex(r => new { r.UserId, r.Status });
        }
    }
}