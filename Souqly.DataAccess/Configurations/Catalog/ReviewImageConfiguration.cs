
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Catalog;

namespace Souqly.Domain.Configurations.Catalog
{
    public class ReviewImageConfiguration : IEntityTypeConfiguration<ReviewImage>
    {
        public void Configure(EntityTypeBuilder<ReviewImage> builder)
        {
            builder.ToTable("ReviewImages");

            builder.HasKey(ri => ri.Id);

            builder.Property(ri => ri.Path)
                   .IsRequired()
                   .HasMaxLength(500);
        }
    }
}
