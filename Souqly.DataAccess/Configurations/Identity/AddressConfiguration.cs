using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Identity
{
    internal class AddressConfiguration : IEntityTypeConfiguration<Address>
    {
        public void Configure(EntityTypeBuilder<Address> builder)
        {
            builder.Property(a => a.FullName).HasMaxLength(200);
            builder.Property(a => a.PhoneNumber).HasMaxLength(30);
            builder.Property(a => a.Governorate).HasMaxLength(100);
            builder.Property(a => a.City).HasMaxLength(100);
            builder.Property(a => a.Street).HasMaxLength(200);
            builder.Property(a => a.BuildingNumber).HasMaxLength(50);
            builder.Property(a => a.Floor).HasMaxLength(50);
            builder.Property(a => a.ApartmentNumber).HasMaxLength(50);
            builder.Property(a => a.Landmark).HasMaxLength(200);
            builder.Property(a => a.Label).HasMaxLength(50);

            builder.HasIndex(a => new { a.UserId, a.IsDefault });
        }
    }
}