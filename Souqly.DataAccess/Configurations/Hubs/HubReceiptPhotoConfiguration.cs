using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Hubs;

namespace Souqly.DataAccess.Configurations.Hubs;

internal sealed class HubReceiptPhotoConfiguration : IEntityTypeConfiguration<HubReceiptPhoto>
{
    public void Configure(EntityTypeBuilder<HubReceiptPhoto> builder)
    {
        builder.ToTable("HubReceiptPhotos", table => table.HasCheckConstraint("CK_HubReceiptPhotos_Purpose", "[Purpose] IN ('Check', 'Pack')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Path).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Purpose).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Caption).HasMaxLength(250);
    }
}
