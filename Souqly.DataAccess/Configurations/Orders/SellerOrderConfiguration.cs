using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Orders;


namespace Souqly.DataAccess.Configurations.Orders
{
    internal class SellerOrderConfiguration : IEntityTypeConfiguration<SellerOrder>
    {
        public void Configure(EntityTypeBuilder<SellerOrder> builder)
        {
            builder.HasOne(s => s.ParentOrder)
                   .WithMany(p => p.SellerOrders)
                   .HasForeignKey(s => s.ParentOrderId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(s => s.Storefront)
                   .WithMany()
                   .HasForeignKey(s => s.StorefrontId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.Hub)
                   .WithMany()
                   .HasForeignKey(s => s.HubId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.CustomRequest)
                   .WithOne()
                   .HasForeignKey<SellerOrder>(s => s.CustomRequestId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(s => s.CustomRequestId).IsUnique();

            builder.HasIndex(s => s.Reference).IsUnique();

            builder.Property(s => s.Reference).HasMaxLength(30).IsRequired();

            builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);

            builder.Property(s => s.PaymentMethod).HasConversion<string>().HasMaxLength(30);

            builder.Property(s => s.Subtotal).HasPrecision(18, 2);
            
            builder.Property(s => s.DeliveryFee).HasPrecision(18, 2);
            
            builder.Property(s => s.DepositAmount).HasPrecision(18, 2);
           
            builder.Property(s => s.CodBalance).HasPrecision(18, 2);
            
            builder.Property(s => s.CommissionRate).HasPrecision(5, 4);
            
            builder.Property(s => s.CommissionBasis).HasPrecision(18, 2);
           
            builder.Property(s => s.CommissionAmount).HasPrecision(18, 2);

            builder.Property(s => s.SellerCourierName).HasMaxLength(100);

            builder.Property(s => s.SellerTrackingRef).HasMaxLength(100);


        }
    }
}
