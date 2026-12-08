
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Catalog;

namespace Souqly.DataAccess.Configurations.Catalog
{
    public class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
    {
        public void Configure(EntityTypeBuilder<ProductAttribute> builder)
        {
            builder.ToTable("ProductAttributes");

            builder.HasKey(pa => pa.Id);

            builder.Property(pa => pa.Name)
                   .IsRequired()
                   .HasMaxLength(100);

            builder.Property(pa => pa.Value)
                   .IsRequired()
                   .HasMaxLength(200);

            builder.HasOne(pa => pa.Product)
                   .WithMany(p => p.ProductAttributes)
                   .HasForeignKey(pa => pa.ProductId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
