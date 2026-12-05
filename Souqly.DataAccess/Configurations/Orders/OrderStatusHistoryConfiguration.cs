using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Orders;


namespace Souqly.DataAccess.Configurations.Orders
{
    internal class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.HasOne(o => o.SellerOrder)
                   .WithMany()
                   .HasForeignKey(o => o.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(o => o.FromStatus).HasMaxLength(30).IsRequired();

            builder.Property(o => o.ToStatus).HasMaxLength(30).IsRequired();

            builder.Property(o => o.Reason).HasMaxLength(500);

        }
    }
}
