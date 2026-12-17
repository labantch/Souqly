using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
    {
        public void Configure(EntityTypeBuilder<Shipment> builder)
        {
            builder.HasOne(s => s.SellerOrder)
                   .WithMany()
                   .HasForeignKey(s => s.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.DeliveryProvider)
                   .WithMany(dp => dp.Shipments)
                   .HasForeignKey(s => s.DeliveryProviderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.Address)
                   .WithMany()
                   .HasForeignKey(s => s.AddressId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(s => s.TrackingNumber).IsUnique();

            builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(s => s.TrackingNumber).HasMaxLength(100).IsRequired();
            builder.Property(s => s.Carrier).HasMaxLength(100);
            builder.Property(s => s.DeliveryFee).HasPrecision(18, 2);
            builder.Property(s => s.DeliveryNotes).HasMaxLength(1000);
            builder.Property(s => s.ProofPhotoUrl).HasMaxLength(500);
            builder.Property(s => s.RecipientSignatureUrl).HasMaxLength(500);
            builder.Property(s => s.RecipientName).HasMaxLength(200);
            builder.Property(s => s.FailureReason).HasMaxLength(500);
        }
    }
}