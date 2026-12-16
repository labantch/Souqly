using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services.Catalog;
using Souqly.Business.Services.Cart___Orders;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Hubs;
using Souqly.DataAccess.Repositories;
using Souqly.DataAccess.Services.Hubs;
using Souqly.DataAccess.Services.Platform;
using Souqly.DataAccess.Services;

var builder = WebApplication.CreateBuilder(args);

// Existing presentation setup
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<SouqlyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped<ICatalogDiscoveryRepository, CatalogDiscoveryRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();

builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ICatalogDiscoveryService, CatalogDiscoveryService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICancellationRepository, CancellationRepository>();
builder.Services.AddScoped<ICustomRequestRepository, CustomRequestRepository>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ISellerOrderService, SellerOrderService>();
builder.Services.AddScoped<ICancellationService, CancellationService>();
builder.Services.AddScoped<ICustomRequestService, CustomRequestService>();

// Identity is supported by the existing SouqlyDbContext inheritance.
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>()
    .AddEntityFrameworkStores<SouqlyDbContext>()
    .AddDefaultTokenProviders();

// Member 5: Hubs + Platform services
builder.Services.AddScoped<HubScope>();
builder.Services.AddScoped<IHubWorkflowService, HubWorkflowService>();
builder.Services.AddScoped<IHubConfigurationService, HubConfigurationService>();
builder.Services.AddScoped<IHubAdminService, HubAdminService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
//builder.Services.AddScoped<IPlatformAdminService, PlatformAdminService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddHostedService<HubReplacementExpiryWorker>();

builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<HubScopeMiddleware>();
app.UseAuthorization();

// Keep the existing static-asset mapping and add the Areas route for Admin/Hub.
app.MapStaticAssets();
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();