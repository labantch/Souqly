using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Orders;


namespace Souqly.DataAccess.Configurations.Orders
{
    internal class CancellationRequestConfiguration : IEntityTypeConfiguration<CancellationRequest>
    {
        public void Configure(EntityTypeBuilder<CancellationRequest> builder)
        {
            builder.HasOne(c => c.SellerOrder)
                   .WithMany()
                   .HasForeignKey(c => c.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(c => c.Reason).HasMaxLength(500);

            builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);

            builder.Property(c => c.DecisionReason).HasMaxLength(500);

            builder.Property(c => c.RestockOutcome).HasMaxLength(30);
        }
    }
}
