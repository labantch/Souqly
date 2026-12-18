using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Orders;

namespace Souqly.Domain.Configurations.Orders
{
    internal class ParentOrderConfiguration : IEntityTypeConfiguration<ParentOrder>
    {
        public void Configure(EntityTypeBuilder<ParentOrder> builder)
        {
            builder.Ignore(p => p.Customer);
            builder.HasOne<ApplicationUser>()
                   .WithMany()
                   .HasForeignKey(p => p.CustomerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(p => p.Reference).HasMaxLength(30).IsRequired();

            builder.HasIndex(p => p.Reference).IsUnique();

            builder.Property(p => p.GrandTotal).HasPrecision(18, 2);

            builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30);

            builder.Property(p => p.ContactName).HasMaxLength(120).IsRequired();
            builder.Property(p => p.ContactPhone).HasMaxLength(30).IsRequired();
            builder.Property(p => p.ShippingAddress).HasMaxLength(500).IsRequired();
        }
    }
}
