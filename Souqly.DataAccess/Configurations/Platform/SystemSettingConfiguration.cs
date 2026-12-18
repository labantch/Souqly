using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Platform;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Platform;

internal sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("SystemSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Key).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Value).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => x.Key).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.SetNull);
        var seedTimestamp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        builder.HasData(
            new SystemSetting { Id = 1, Key = "Hub.HandlingDays.Default", Value = "1", Description = "Default hub handling days.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 2, Key = "Hub.ClosedDays.Default", Value = "Friday", Description = "Default hub closed day(s).", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 3, Key = "Hub.ReplacementWaitDays", Value = "3", Description = "Days allowed for seller replacement after a failed hub check.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 4, Key = "Hub.LateGraceDays", Value = "3", Description = "Late seller grace period in days.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 5, Key = "Notification.InAppEnabled", Value = "true", Description = "In-app notifications are required.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 6, Key = "Notification.EmailEnabled", Value = "false", Description = "Enable email notifications when a provider is configured.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 7, Key = "Notification.SmsEnabled", Value = "false", Description = "Enable SMS notifications when a provider is configured.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 8, Key = "Checkout.DeliveryFeePerSeller", Value = "50", Description = "Delivery fee in EGP charged per seller/workshop in an order.", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 9, Key = "Checkout.CommissionRate", Value = "0.10", Description = "Souqly commission rate on each seller order (0.10 = 10%).", UpdatedAt = seedTimestamp },
            new SystemSetting { Id = 10, Key = "Checkout.CodDepositRate", Value = "0.20", Description = "Online deposit share required for cash-on-delivery orders (0.20 = 20%).", UpdatedAt = seedTimestamp });
    }
}
