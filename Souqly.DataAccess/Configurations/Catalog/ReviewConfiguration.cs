
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.DataAccess.Configurations.Catalog
{
    public class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.ToTable("Reviews", table =>
                table.HasCheckConstraint(
                    "CK_Reviews_Rating",
                    "[Rating] >= 1 AND [Rating] <= 5"
                )
            );

            builder.HasKey(r => r.Id);

            builder.Property(r => r.Comment)
                   .HasMaxLength(1000);

            builder.HasOne(r => r.Product)
                   .WithMany(p => p.Reviews)
                   .HasForeignKey(r => r.ProductId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(r => r.ReviewImages)
                   .WithOne(ri => ri.Review)
                   .HasForeignKey(ri => ri.ReviewId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
