using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Orders
{
    internal class ParentOrderConfiguration : IEntityTypeConfiguration<ParentOrder>
    {
        public void Configure(EntityTypeBuilder<ParentOrder> builder)
        {
            builder.HasOne(p => p.Customer)
                   .WithMany()
                   .HasForeignKey(p => p.CustomerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(p => p.Reference).HasMaxLength(30).IsRequired();

            builder.HasIndex(p => p.Reference).IsUnique();

            builder.Property(p => p.GrandTotal).HasPrecision(18, 2);

            builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);
        }
    }
}
