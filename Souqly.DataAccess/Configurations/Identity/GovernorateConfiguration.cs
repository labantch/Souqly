using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Identity;

internal sealed class GovernorateConfiguration : IEntityTypeConfiguration<Governorate>
{
    public void Configure(EntityTypeBuilder<Governorate> builder)
    {
        builder.ToTable("Governorates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasData(
            new Governorate { Id = 1, Name = "Cairo" },
            new Governorate { Id = 2, Name = "Giza" },
            new Governorate { Id = 3, Name = "Qalyubia" },
            new Governorate { Id = 4, Name = "Alexandria" });
    }
}
