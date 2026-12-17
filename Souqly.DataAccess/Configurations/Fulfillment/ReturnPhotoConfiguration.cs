using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.DataAccess.Configurations.Fulfillment
{
    internal class ReturnPhotoConfiguration : IEntityTypeConfiguration<ReturnPhoto>
    {
        public void Configure(EntityTypeBuilder<ReturnPhoto> builder)
        {
            builder.HasOne(p => p.ReturnRequest)
                   .WithMany(r => r.Photos)
                   .HasForeignKey(p => p.ReturnRequestId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.Property(p => p.Url).HasMaxLength(500).IsRequired();
            builder.Property(p => p.Stage).HasConversion<string>().HasMaxLength(30);
            builder.Property(p => p.Caption).HasMaxLength(500);
        }
    }
}