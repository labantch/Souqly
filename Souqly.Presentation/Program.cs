using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;

using Souqly.Business.Interfaces.Gateways;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services.Catalog;
using Souqly.Business.Services.Cart___Orders;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Services.Identity;
using Souqly.DataAccess.Entities.Identity;
using Souqly.DataAccess.Hubs;
using Souqly.DataAccess.Repositories;
using Souqly.DataAccess.Services;
using Souqly.DataAccess.Services.Hubs;
using Souqly.DataAccess.Services.Platform;

using Souqly.Presentation.Localization;
using Souqly.DataAccess.Services.Payments;
using Souqly.Business.Services.Fulfillment;

var builder = WebApplication.CreateBuilder(args);

// Existing presentation setup
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<SouqlyDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlServerOptions => sqlServerOptions.EnableRetryOnFailure()));

// Generic repository
builder.Services.AddScoped(
    typeof(IGenericRepository<,>),
    typeof(GenericRepository<,>));

// Catalog repositories
builder.Services.AddScoped<ICatalogDiscoveryRepository, CatalogDiscoveryRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// Catalog services
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICatalogDiscoveryService, CatalogDiscoveryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IReviewService, ReviewService>();

// Cart and order repositories
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICancellationRepository, CancellationRepository>();
builder.Services.AddScoped<ICustomRequestRepository, CustomRequestRepository>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ISellerOrderService, SellerOrderService>();
builder.Services.AddScoped<ICancellationService, CancellationService>();
builder.Services.AddScoped<ICustomRequestService, CustomRequestService>();

// Member 1: Identity & Access
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

    options.SignIn.RequireConfirmedEmail =
        builder.Configuration.GetValue("Identity:RequireConfirmedEmail", false);
})
    .AddEntityFrameworkStores<SouqlyDbContext>()
    .AddSignInManager<SouqlySignInManager>()
    .AddErrorDescriber<BilingualIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

// Fulfillment services
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IShipmentService, ShipmentService>();
builder.Services.AddScoped<IRefundService, RefundService>();
builder.Services.AddScoped<IReturnRequestService, ReturnRequestService>();
builder.Services.AddScoped<IDisputeService, DisputeService>();
builder.Services.AddScoped<IEarningsService, EarningsService>();
builder.Services.AddScoped<IPayoutService, PayoutService>();

// Paymob gateway
builder.Services.Configure<PaymobSettings>(
    builder.Configuration.GetSection("Paymob"));

builder.Services.Configure<KashierSettings>(
    builder.Configuration.GetSection("Kashier"));

builder.Services.AddHttpClient();
builder.Services.AddScoped<PaymobGateway>();
builder.Services.AddScoped<KashierGateway>();
// Kashier wins when it has credentials; otherwise Paymob (or the Development sandbox) is used.
builder.Services.AddScoped<IPaymentGateway>(provider =>
{
    var kashier = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<KashierSettings>>().Value;
    return kashier.IsConfigured
        ? provider.GetRequiredService<KashierGateway>()
        : provider.GetRequiredService<PaymobGateway>();
});

// Secure cookies are dropped by browsers on plain-HTTP localhost runs, which bounced
// signed-in users back to login. Keep Secure in production, allow it on the request in development.
var cookieSecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    // Identity cookie configuration
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = cookieSecurePolicy;

    options.SlidingExpiration = true;
});

// Suspensions and new roles take effect within a minute.
builder.Services.Configure<SecurityStampValidatorOptions>(
    options => options.ValidationInterval = TimeSpan.FromMinutes(1));

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<IAccountEmailSender, SmtpAccountEmailSender>();

// Identity services
builder.Services.AddScoped<IGovernorateService, GovernorateService>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<ISellerCoverageService, SellerCoverageService>();
builder.Services.AddScoped<ISellerApplicationService, SellerApplicationService>();
builder.Services.AddScoped<IAccountAdminService, AccountAdminService>();

// Member 5: Hubs + Platform services
builder.Services.AddScoped<HubScope>();
builder.Services.AddScoped<IHubWorkflowService, HubWorkflowService>();
builder.Services.AddScoped<IHubConfigurationService, HubConfigurationService>();
builder.Services.AddScoped<IHubAdminService, HubAdminService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddScoped<IPlatformAdminService, PlatformAdminService>();

builder.Services.AddScoped<IAuditLogService, AuditLogService>();

builder.Services.AddHostedService<HubReplacementExpiryWorker>();
builder.Services.AddHostedService<PaymentExpiryWorker>();

builder.Services.AddScoped<IStorefrontService, StorefrontService>();

builder.Services.AddAuthorization();

var app = builder.Build();

// Seed Identity data
await IdentitySeeder.SeedAsync(
    app.Services,
    app.Configuration,
    app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseStatusCodePagesWithReExecute("/error/{0}");

app.UseRouting();

// Localization
// Only the UI culture changes, so number and date parsing stays the same in every module.
// "?culture=ar&ui-culture=ar" switches language and is remembered in a cookie.
var localization = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en-US", "en"),
    SupportedCultures = [new CultureInfo("en-US")],
    SupportedUICultures = [new CultureInfo("en"), new CultureInfo("ar")]
};

localization.RequestCultureProviders =
[
    new QueryStringRequestCultureProvider(),
    new CookieRequestCultureProvider()
];

app.UseRequestLocalization(localization);

app.Use(async (context, next) =>
{
    if (context.Request.Query["ui-culture"].ToString() is "ar" or "en")
    {
        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(
                new RequestCulture(
                    "en-US",
                    context.Request.Query["ui-culture"].ToString())),
            new CookieOptions
            {
                MaxAge = TimeSpan.FromDays(365),
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
    }

    await next(context);
});

app.UseRateLimiter();

app.UseAuthentication();

app.UseMiddleware<HubScopeMiddleware>();

app.UseAuthorization();

// Static assets and routing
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