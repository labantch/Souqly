using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class EarningAdjustmentConfiguration : IEntityTypeConfiguration<EarningAdjustment>
    {
        public void Configure(EntityTypeBuilder<EarningAdjustment> builder)
        {
            builder.HasOne(ea => ea.SellerEarning)
                   .WithMany()
                   .HasForeignKey(ea => ea.SellerEarningId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.Property(ea => ea.Amount).HasPrecision(18, 2);
            builder.Property(ea => ea.Reason).HasMaxLength(500);
        }
    }
}