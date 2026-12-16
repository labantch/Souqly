using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Identity;

internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20);
        builder.Property(x => x.ProfileImagePath).HasMaxLength(500);
    }
}

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("Addresses");
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Street).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Building).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(300);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.HasIndex(x => x.UserId);
        // At most one default address per user.
        builder.HasIndex(x => new { x.UserId, x.IsDefault }).IsUnique().HasFilter("[IsDefault] = 1");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Governorate).WithMany().HasForeignKey(x => x.GovernorateId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SellerApplicationConfiguration : IEntityTypeConfiguration<SellerApplication>
{
    public void Configure(EntityTypeBuilder<SellerApplication> builder)
    {
        builder.ToTable("SellerApplications");
        builder.Property(x => x.BusinessName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DecisionReason).HasMaxLength(500);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        // At most one pending application per user.
        builder.HasIndex(x => x.UserId).IsUnique().HasFilter("[Status] = 'Pending'");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SellerGovernorateConfiguration : IEntityTypeConfiguration<SellerGovernorate>
{
    public void Configure(EntityTypeBuilder<SellerGovernorate> builder)
    {
        builder.ToTable("SellerGovernorates");
        builder.HasKey(x => new { x.StorefrontId, x.GovernorateId });
        builder.HasOne(x => x.Storefront).WithMany().HasForeignKey(x => x.StorefrontId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Governorate).WithMany().HasForeignKey(x => x.GovernorateId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DeliveryProviderConfiguration : IEntityTypeConfiguration<DeliveryProvider>
{
    public void Configure(EntityTypeBuilder<DeliveryProvider> builder)
    {
        builder.ToTable("DeliveryProviders");
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<DeliveryProvider>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
