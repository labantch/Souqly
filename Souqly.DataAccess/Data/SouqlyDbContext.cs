using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Identity;
using Souqly.Domain.Entities.Orders;


namespace Souqly.DataAccess.Data;

public class SouqlyDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public DbSet<ParentOrder> ParentOrders { get; set; }
    public DbSet<SellerOrder> SellerOrders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<CustomRequest> CustomRequests { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<CartItem> CartItems { get; set; }

    public DbSet<Category> Categories { get; set; }
    public DbSet<ProductAttribute> ProductAttributes { get; set; }
    public DbSet<ProductImage> ProductImages { get; set; }
    public DbSet<Review> Reviews { get; set; }
    public DbSet<ReviewImage> ReviewImages { get; set; }
    public DbSet<Storefront> Storefronts { get; set; }

    public SouqlyDbContext(DbContextOptions<SouqlyDbContext> options): base(options)
    {
        
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(SouqlyDbContext).Assembly);
    }
}
