using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Souqly.DataAccess.Entities.Orders;

namespace Souqly.DataAccess.Configurations.Orders
{
    internal class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.ToTable(t => t.HasCheckConstraint("CK_CartItems_Quantity_Positive", "[Quantity] > 0"));

            builder.HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();

            builder.HasOne(c => c.Product)
                   .WithMany()
                   .HasForeignKey(c => c.ProductId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.User)
                   .WithMany()
                   .HasForeignKey(c => c.UserId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
