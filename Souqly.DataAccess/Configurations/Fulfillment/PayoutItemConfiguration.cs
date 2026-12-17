using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class PayoutItemConfiguration : IEntityTypeConfiguration<PayoutItem>
    {
        public void Configure(EntityTypeBuilder<PayoutItem> builder)
        {
            builder.HasOne(pi => pi.Payout)
                   .WithMany(p => p.PayoutItems)
                   .HasForeignKey(pi => pi.PayoutId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(pi => pi.SellerEarning)
                   .WithMany(e => e.PayoutItems)
                   .HasForeignKey(pi => pi.SellerEarningId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(pi => pi.Amount).HasPrecision(18, 2);

            builder.HasIndex(pi => new { pi.PayoutId, pi.SellerEarningId }).IsUnique();
        }
    }
}