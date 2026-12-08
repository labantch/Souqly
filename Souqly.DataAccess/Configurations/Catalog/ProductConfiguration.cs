
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Catalog;

namespace Souqly.DataAccess.Configurations.Catalog
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.NameAr)
                   .HasMaxLength(200);

            builder.Property(p => p.NameEn)
                   .HasMaxLength(200);

            builder.Property(p => p.Price)
                   .HasPrecision(18, 2);

            builder.Property(p => p.Status)
                   .HasConversion<string>();

            builder.Property(p => p.FulfillmentType)
                   .HasConversion<string>();

            builder.Property(p => p.RejectReason)
                   .HasMaxLength(500);

            builder.Property(p => p.RowVersion)
                   .IsRowVersion();

            builder.HasOne(p => p.Storefront)
                   .WithMany(s => s.Products)
                   .HasForeignKey(p => p.StorefrontId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Category)
                   .WithMany()
                   .HasForeignKey(p => p.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
