using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.CustomRequests;


namespace Souqly.DataAccess.Configurations.CustomRequests
{
    internal class CustomRequestConfiguration : IEntityTypeConfiguration<CustomRequest>
    {
        public void Configure(EntityTypeBuilder<CustomRequest> builder)
        {
            builder.ToTable(t => t.HasCheckConstraint("CK_CustomRequests_Quantity_Positive", "[Quantity]>0"));

            builder.HasOne(c => c.Customer)
                   .WithMany()
                   .HasForeignKey(c => c.CustomerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Storefront)
                   .WithMany()
                   .HasForeignKey(c => c.StorefrontId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Product)
                   .WithMany()
                   .HasForeignKey(c => c.ProductId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.Property(c => c.Description).HasMaxLength(2000).IsRequired();

            builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);

            builder.Property(c => c.QuotePrice).HasPrecision(18, 2);

            builder.Property(c => c.DeclineReason).HasMaxLength(500);

        }
    }
}
