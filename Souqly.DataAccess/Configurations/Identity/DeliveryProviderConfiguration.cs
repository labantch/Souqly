using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Identity
{
    internal class DeliveryProviderConfiguration : IEntityTypeConfiguration<DeliveryProvider>
    {
        public void Configure(EntityTypeBuilder<DeliveryProvider> builder)
        {
            builder.Property(dp => dp.Name).HasMaxLength(100).IsRequired();
            builder.Property(dp => dp.Code).HasMaxLength(50);
            builder.Property(dp => dp.Description).HasMaxLength(500);
            builder.Property(dp => dp.ApiEndpoint).HasMaxLength(500);
            builder.Property(dp => dp.ApiKey).HasMaxLength(500);

            builder.HasIndex(dp => dp.Code).IsUnique();
        }
    }
}