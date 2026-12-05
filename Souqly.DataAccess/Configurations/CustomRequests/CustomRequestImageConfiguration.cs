using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.CustomRequests;

namespace Souqly.DataAccess.Configurations.CustomRequests
{
    internal class CustomRequestImageConfiguration : IEntityTypeConfiguration<CustomRequestImage>
    {
        public void Configure(EntityTypeBuilder<CustomRequestImage> builder)
        {
            builder.HasOne(c => c.CustomRequest)
                   .WithMany(cr => cr.CustomRequestImages)
                   .HasForeignKey(c => c.CustomRequestId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.Property(c => c.Path).HasMaxLength(500).IsRequired();
        }
    }
}
