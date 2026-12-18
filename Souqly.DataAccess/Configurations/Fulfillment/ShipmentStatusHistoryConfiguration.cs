using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class ShipmentStatusHistoryConfiguration : IEntityTypeConfiguration<ShipmentStatusHistory>
    {
        public void Configure(EntityTypeBuilder<ShipmentStatusHistory> builder)
        {
            builder.HasOne(h => h.Shipment)
                   .WithMany(s => s.StatusHistories)
                   .HasForeignKey(h => h.ShipmentId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.Property(h => h.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(h => h.Location).HasMaxLength(200);
            builder.Property(h => h.Note).HasMaxLength(1000);

            builder.HasIndex(h => new { h.ShipmentId, h.CreatedAt });
        }
    }
}