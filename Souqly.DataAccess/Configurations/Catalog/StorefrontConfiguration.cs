
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Catalog;

namespace Souqly.DataAccess.Configurations.Catalog
{
    public class StorefrontConfiguration : IEntityTypeConfiguration<Storefront>
    {
        public void Configure(EntityTypeBuilder<Storefront> builder)
        {
            builder.ToTable("Storefronts");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.NameAr)
                   .IsRequired()
                   .HasMaxLength(150);

            builder.Property(s => s.NameEn)
                   .IsRequired()
                   .HasMaxLength(150);

            builder.Property(s => s.LogoPath)
                   .HasMaxLength(500);

            builder.Property(s => s.BannerPath)
                   .HasMaxLength(500);

            builder.Property(s => s.Status)
                   .IsRequired()
                   .HasMaxLength(30);

            builder.HasIndex(s => s.SellerUserId)
                   .IsUnique();

            builder.Property(s => s.RowVersion)
                   .IsRowVersion();

            builder.HasMany(s => s.Products)
                   .WithOne(p => p.Storefront)
                   .HasForeignKey(p => p.StorefrontId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
