using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Souqly.DataAccess.Entities.Catalog;
using Souqly.DataAccess.Entities.CustomRequests;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Entities.Orders;


namespace Souqly.DataAccess.Data;

public class SouqlyDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public DbSet<ParentOrder> ParentOrders { get; set; }
    public DbSet<SellerOrder> SellerOrders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<CustomRequest> CustomRequests { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<CartItem> CartItems { get; set; }

    public SouqlyDbContext(DbContextOptions<SouqlyDbContext> options): base(options)
    {
        
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(SouqlyDbContext).Assembly);
    }
}
