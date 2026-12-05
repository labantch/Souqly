using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Orders;


namespace Souqly.DataAccess.Configurations.Orders
{
    internal class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable(t => t.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "[Quantity] > 0"));

            builder.HasOne(o => o.SellerOrder)
                   .WithMany(s => s.OrderItems)
                   .HasForeignKey(o => o.SellerOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Product)
                   .WithMany()
                   .HasForeignKey(o => o.ProductId)
                   .OnDelete(DeleteBehavior.Restrict);


            builder.Property(o => o.UnitPriceSnapshot).HasPrecision(18, 2);

            builder.Property(o => o.ProductNameSnapshot).HasMaxLength(200).IsRequired();

        }
    }
}
