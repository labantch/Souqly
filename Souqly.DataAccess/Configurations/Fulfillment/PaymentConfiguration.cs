using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.HasOne(p => p.ParentOrder)
                   .WithMany()
                   .HasForeignKey(p => p.ParentOrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(p => p.TransactionId).IsUnique().HasFilter("[TransactionId] IS NOT NULL");
            builder.HasIndex(p => p.PaymobOrderId).IsUnique().HasFilter("[PaymobOrderId] IS NOT NULL");

            builder.Property(p => p.Method).HasConversion<string>().HasMaxLength(30);
            builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);
            builder.Property(p => p.Amount).HasPrecision(18, 2);
            builder.Property(p => p.RefundedAmount).HasPrecision(18, 2);
            builder.Property(p => p.TransactionId).HasMaxLength(100);
            builder.Property(p => p.GatewayResponse).HasMaxLength(2000);
            builder.Property(p => p.RefundReason).HasMaxLength(500);
            builder.Property(p => p.Gateway).HasMaxLength(50);
        }
    }
}