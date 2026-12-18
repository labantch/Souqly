using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.DTOs.Products;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;
using Souqly.Domain.Enums;
using Souqly.Presentation.Controllers.Admin;
using Xunit;

namespace Souqly.Tests.Controllers;

public class DashboardControllerTests
{
    private const string DashboardView = "~/Views/Areas/Admin/Views/Dashboard/Index.cshtml";

    // ----- Fakes ------------------------------------------------------------

    private sealed class FakeProductService : IProductService
    {
        public IEnumerable<ProductDto> Pending { get; set; } = [];

        public Task<IEnumerable<ProductDto>> GetPendingApprovalAsync() => Task.FromResult(Pending);

        public Task<IEnumerable<ProductDto>> GetByStorefrontAsync(int storefrontId) => throw new NotImplementedException();
        public Task<ProductDto?> GetByIdAsync(int id) => throw new NotImplementedException();
        public Task<int> CreateAsync(CreateProductDto dto, string webRootPath) => throw new NotImplementedException();
        public Task UpdateAsync(UpdateProductDto dto, string webRootPath) => throw new NotImplementedException();
        public Task SubmitForApprovalAsync(int productId, int storefrontId) => throw new NotImplementedException();
        public Task ApproveAsync(int productId, Guid adminId) => throw new NotImplementedException();
        public Task RejectAsync(int productId, Guid adminId, string rejectReason) => throw new NotImplementedException();
        public Task SetHiddenAsync(int productId, Guid adminId, bool isHidden) => throw new NotImplementedException();
    }

    private sealed class FakeSellerApplicationService : ISellerApplicationService
    {
        public IReadOnlyList<SellerApplicationDto> Pending { get; set; } = [];
        public Exception? ThrowOnGetByStatus { get; set; }
        public SellerApplicationStatus? LastRequestedStatus { get; private set; }

        public Task<IReadOnlyList<SellerApplicationDto>> GetByStatusAsync(SellerApplicationStatus status, CancellationToken ct = default)
        {
            LastRequestedStatus = status;
            if (ThrowOnGetByStatus is not null) throw ThrowOnGetByStatus;
            return Task.FromResult(Pending);
        }

        public Task<SellerApplicationDto?> GetLatestForUserAsync(Guid userId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task SubmitAsync(Guid userId, string businessName, string description, string phone, string nationalId, string location, string nationalIdFrontPath, string nationalIdBackPath, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DecideAsync(Guid adminId, int applicationId, bool approve, string? reason, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeHubAdminService : IHubAdminService
    {
        public IReadOnlyList<HubExceptionDto> OpenExceptions { get; set; } = [];
        public Exception? ThrowOnGetOpenExceptions { get; set; }

        public Task<IReadOnlyList<HubExceptionDto>> GetOpenExceptionsAsync(CancellationToken cancellationToken = default)
        {
            if (ThrowOnGetOpenExceptions is not null) throw ThrowOnGetOpenExceptions;
            return Task.FromResult(OpenExceptions);
        }

        public Task<HubPhotoDto?> GetPhotoAsync(int photoId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ResolveExceptionAsync(Guid adminUserId, ResolveHubExceptionDto request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ProcessExpiredReplacementsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ProcessLateSellerOrdersAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeUserStore : IUserStore<ApplicationUser>
    {
        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotImplementedException();
        public void Dispose() { }
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    private sealed class FakeUserManager(ApplicationUser? user) : UserManager<ApplicationUser>(
        new FakeUserStore(),
        Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
        new PasswordHasher<ApplicationUser>(),
        [],
        [],
        new UpperInvariantLookupNormalizer(),
        new IdentityErrorDescriber(),
        new EmptyServiceProvider(),
        NullLogger<UserManager<ApplicationUser>>.Instance)
    {
        public override Task<ApplicationUser?> GetUserAsync(ClaimsPrincipal principal) => Task.FromResult(user);
    }

    // ----- Helpers ----------------------------------------------------------

    private static ApplicationUser Admin(string fullName) => new()
    {
        Id = Guid.NewGuid(),
        FullName = fullName,
        UserName = "admin@souqly.test",
        Email = "admin@souqly.test"
    };

    private static SellerApplicationDto SellerApplication(int id) => new(
        id,
        Guid.NewGuid(),
        $"Applicant {id}",
        $"applicant{id}@souqly.test",
        $"Atelier {id}",
        "Handmade goods",
        "01000000000",
        "29001011234567",
        "Cairo",
        "uploads/seller-id/front.jpg",
        "uploads/seller-id/back.jpg",
        SellerApplicationStatus.Pending,
        null,
        DateTime.UtcNow);

    private static HubExceptionDto HubException(int id) => new(
        id,
        id,
        $"SO-{id}",
        1,
        HubReceiptStatus.CheckFailed,
        "Damaged item",
        DateTime.UtcNow,
        DateTime.UtcNow,
        HubExceptionDecision.None,
        null,
        []);

    private static (DashboardController Controller, FakeProductService Products, FakeSellerApplicationService Sellers, FakeHubAdminService Hubs) CreateController(
        ApplicationUser? user = null, ClaimsPrincipal? principal = null)
    {
        var products = new FakeProductService();
        var sellers = new FakeSellerApplicationService();
        var hubs = new FakeHubAdminService();

        var controller = new DashboardController(
            products,
            sellers,
            hubs,
            new FakeUserManager(user),
            NullLogger<DashboardController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = principal ?? new ClaimsPrincipal(new ClaimsIdentity())
                }
            }
        };

        return (controller, products, sellers, hubs);
    }

    // ----- Tests ------------------------------------------------------------

    [Fact]
    public async Task Index_returns_the_dashboard_view()
    {
        var (controller, _, _, _) = CreateController(Admin("Dina El-Sharkawy"));

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal(DashboardView, view.ViewName);
    }

    [Fact]
    public async Task Index_populates_pending_products_from_product_service()
    {
        var (controller, products, _, _) = CreateController(Admin("Dina El-Sharkawy"));
        products.Pending =
        [
            new ProductDto { Id = 1 },
            new ProductDto { Id = 2 },
            new ProductDto { Id = 3 }
        ];

        await controller.Index();

        Assert.Equal(3, (int)controller.ViewBag.PendingProductsCount);
    }

    [Fact]
    public async Task Index_populates_pending_sellers_from_seller_application_service()
    {
        var (controller, _, sellers, _) = CreateController(Admin("Dina El-Sharkawy"));
        sellers.Pending = [SellerApplication(1), SellerApplication(2)];

        await controller.Index();

        Assert.Equal(SellerApplicationStatus.Pending, sellers.LastRequestedStatus);
        Assert.Equal(2, (int)controller.ViewBag.PendingSellersCount);
    }

    [Fact]
    public async Task Index_populates_open_exceptions_from_hub_admin_service()
    {
        var (controller, _, _, hubs) = CreateController(Admin("Dina El-Sharkawy"));
        hubs.OpenExceptions = [HubException(1), HubException(2), HubException(3), HubException(4)];

        await controller.Index();

        Assert.Equal(4, (int)controller.ViewBag.OpenExceptionsCount);
    }

    [Fact]
    public async Task Index_keeps_settlements_due_as_a_marked_sample()
    {
        var (controller, _, _, _) = CreateController(Admin("Dina El-Sharkawy"));

        await controller.Index();

        Assert.Equal(4, (int)controller.ViewBag.SampleSettlementsDue);
    }

    [Fact]
    public async Task Index_zeroes_counts_when_services_return_empty_collections()
    {
        var (controller, _, _, _) = CreateController(Admin("Dina El-Sharkawy"));

        var result = await controller.Index();

        Assert.IsType<ViewResult>(result);
        Assert.Equal(0, (int)controller.ViewBag.PendingProductsCount);
        Assert.Equal(0, (int)controller.ViewBag.PendingSellersCount);
        Assert.Equal(0, (int)controller.ViewBag.OpenExceptionsCount);
    }

    [Fact]
    public async Task Index_uses_the_signed_in_admin_full_name()
    {
        var (controller, _, _, _) = CreateController(Admin("  Dina El-Sharkawy  "));

        await controller.Index();

        Assert.Equal("Dina El-Sharkawy", (string?)controller.ViewBag.AdminDisplayName);
    }

    [Fact]
    public async Task Index_falls_back_to_administrator_when_user_has_no_full_name()
    {
        var (controller, _, _, _) = CreateController(Admin("   "));

        await controller.Index();

        Assert.Equal("Administrator", (string?)controller.ViewBag.AdminDisplayName);
    }

    [Fact]
    public async Task Index_falls_back_to_full_name_claim_when_user_is_not_found()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("FullName", "Claim Admin")], "test"));
        var (controller, _, _, _) = CreateController(user: null, principal: principal);

        await controller.Index();

        Assert.Equal("Claim Admin", (string?)controller.ViewBag.AdminDisplayName);
    }

    [Fact]
    public async Task Index_still_renders_when_optional_metrics_fail()
    {
        var (controller, products, sellers, hubs) = CreateController(Admin("Dina El-Sharkawy"));
        products.Pending = [new ProductDto { Id = 1 }];
        sellers.ThrowOnGetByStatus = new InvalidOperationException("sellers unavailable");
        hubs.ThrowOnGetOpenExceptions = new InvalidOperationException("hub exceptions unavailable");

        var result = await controller.Index();

        Assert.IsType<ViewResult>(result);
        Assert.Equal(1, (int)controller.ViewBag.PendingProductsCount);
        Assert.Equal(0, (int)controller.ViewBag.PendingSellersCount);
        Assert.Equal(0, (int)controller.ViewBag.OpenExceptionsCount);
    }

    [Fact]
    public void Controller_keeps_admin_area_role_guard_and_routes()
    {
        var type = typeof(DashboardController);

        Assert.Equal("Admin", type.GetCustomAttribute<AreaAttribute>()?.RouteValue);

        var authorize = type.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(AppRoles.Administrator, authorize!.Roles);

        Assert.Equal("admin", type.GetCustomAttribute<RouteAttribute>()?.Template);

        var index = type.GetMethod(nameof(DashboardController.Index))!;
        var httpGetTemplates = index.GetCustomAttributes<HttpGetAttribute>()
            .Select(a => a.Template ?? string.Empty)
            .OrderBy(t => t, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(["", "dashboard"], httpGetTemplates);
    }
}
