using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class PayoutConfiguration : IEntityTypeConfiguration<Payout>
    {
        public void Configure(EntityTypeBuilder<Payout> builder)
        {
            builder.HasOne(p => p.Storefront)
                   .WithMany()
                   .HasForeignKey(p => p.StorefrontId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(p => p.Method).HasMaxLength(50);
            builder.Property(p => p.Amount).HasPrecision(18, 2);
            builder.Property(p => p.Reference).HasMaxLength(100);
            builder.Property(p => p.Notes).HasMaxLength(1000);

            builder.HasIndex(p => new { p.StorefrontId, p.Status });
            builder.HasIndex(p => p.Reference).IsUnique();
        }
    }
}