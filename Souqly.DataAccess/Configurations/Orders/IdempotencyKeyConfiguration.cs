using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.Domain.Entities.Orders;


namespace Souqly.Domain.Configurations.Orders
{
    internal class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
    {
        public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
        {
            builder.HasOne(i => i.ParentOrder)
                   .WithOne()
                   .HasForeignKey<IdempotencyKey>(i => i.ParentOrderId)
                   .OnDelete(DeleteBehavior.Cascade);
     
            builder.HasKey(i => i.Key);

            builder.Property(i => i.Key).ValueGeneratedNever();
        }
    }
}
