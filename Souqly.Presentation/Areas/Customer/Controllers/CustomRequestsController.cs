using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Domain.Enums;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.CustomRequests;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/custom-requests")]
public class CustomRequestsController(
    ICustomRequestService customRequestService,
    IStorefrontService storefrontService,
    IProductService productService,
    IHubConfigurationService hubConfigurationService,
    IWebHostEnvironment environment) : Controller
{
    private const string IndexView = "~/Views/Areas/Customer/Views/CustomRequests/Index.cshtml";
    private const string CreateView = "~/Views/Areas/Customer/Views/CustomRequests/Create.cshtml";
    private const string DetailsView = "~/Views/Areas/Customer/Views/CustomRequests/Details.cshtml";
    private const string CheckoutView = "~/Views/Areas/Customer/Views/CustomRequests/Checkout.cshtml";

    private const int MaxImages = 3;
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const decimal DefaultDeliveryFee = 50m;
    private const decimal DefaultCommissionRate = 0.10m;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var requests = await customRequestService.GetCustomerRequestsAsync(userId);
        var viewModels = requests.Select(OrderViewModelMapper.ToCustomRequestDetailViewModel).ToList();
        return View(IndexView, viewModels);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create([FromQuery] int? storeId, [FromQuery] int? productId)
    {
        var model = new CustomRequestCreateViewModel
        {
            StorefrontId = storeId ?? 0,
            ProductId = productId
        };

        await PopulateContextNamesAsync(model);
        return View(CreateView, model);
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomRequestCreateViewModel model)
    {
        var userId = GetUserId();
        if (!ModelState.IsValid)
        {
            await PopulateContextNamesAsync(model);
            return View(CreateView, model);
        }

        try
        {
            var files = CollectFiles(model);
            var savedPaths = await SaveImagesAsync(files);

            var dto = new CustomRequestDto
            {
                CustomerId = userId,
                StorefrontId = model.StorefrontId,
                ProductId = model.ProductId,
                Description = model.Description,
                Quantity = model.Quantity,
                WantedByDate = model.WantedByDate,
                ImagePaths = savedPaths
            };

            var requestId = await customRequestService.SubmitRequestAsync(userId, dto);

            TempData["SuccessMessage"] = "Custom request submitted to the seller.";
            return RedirectToAction(nameof(Details), new { id = requestId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateContextNamesAsync(model);
            return View(CreateView, model);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var dto = await customRequestService.GetByIdAsync(id, userId);
        if (dto == null || dto.CustomerId != userId)
            return NotFound();

        return View(DetailsView, OrderViewModelMapper.ToCustomRequestDetailViewModel(dto));
    }

    [HttpPost("{id:int}/accept-quote")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptQuote(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        try
        {
            await customRequestService.AcceptQuoteAsync(id, userId);
            TempData["SuccessMessage"] = "Quote accepted. Complete online payment to confirm your order.";
            return RedirectToAction(nameof(Checkout), new { id });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpGet("{id:int}/checkout")]
    public async Task<IActionResult> Checkout(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var dto = await customRequestService.GetByIdAsync(id, userId);
        if (dto == null || dto.CustomerId != userId)
            return NotFound();

        if (dto.Status == CustomRequestStatus.ConvertedToOrder && dto.ConvertedParentOrderId.HasValue)
            return RedirectToAction("Details", "Orders", new { area = "Customer", id = dto.ConvertedParentOrderId.Value });

        if (dto.Status != CustomRequestStatus.Accepted)
        {
            TempData["ErrorMessage"] = "Please accept the seller quote before checking out.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = await BuildCheckoutViewModelAsync(dto);
        return View(CheckoutView, vm);
    }

    [HttpPost("{id:int}/checkout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConvertToOrder(int id, CustomRequestCheckoutViewModel model)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var dto = await customRequestService.GetByIdAsync(id, userId);
        if (dto == null || dto.CustomerId != userId)
            return NotFound();

        if (!ModelState.IsValid)
        {
            var rebuilt = await BuildCheckoutViewModelAsync(dto, model);
            return View(CheckoutView, rebuilt);
        }

        try
        {
            if (!Guid.TryParse(model.IdempotencyKey, out var idempotencyKey))
                throw new ArgumentException("Invalid checkout token.");

            var parentOrderId = await customRequestService.ConvertToOrderAsync(
                id,
                userId,
                idempotencyKey,
                model.HubId,
                DefaultDeliveryFee,
                DefaultCommissionRate);

            TempData["SuccessMessage"] = "Online payment confirmed and custom order created!";
            return RedirectToAction("Details", "Orders", new { area = "Customer", id = parentOrderId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var rebuilt = await BuildCheckoutViewModelAsync(dto, model);
            return View(CheckoutView, rebuilt);
        }
    }

    [HttpPost("{id:int}/reject-quote")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectQuote(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        try
        {
            await customRequestService.RejectQuoteAsync(id, userId);
            TempData["SuccessMessage"] = "Quote declined.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        try
        {
            await customRequestService.WithdrawRequestAsync(id, userId);
            TempData["SuccessMessage"] = "Custom request withdrawn.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateContextNamesAsync(CustomRequestCreateViewModel model)
    {
        if (model.ProductId.HasValue && model.ProductId.Value > 0)
        {
            var product = await productService.GetByIdAsync(model.ProductId.Value);
            if (product != null)
            {
                model.ProductTitle = product.NameEn ?? product.NameAr;
                if (model.StorefrontId <= 0)
                    model.StorefrontId = product.StorefrontId;
            }
        }

        if (model.StorefrontId > 0)
        {
            var storefront = await storefrontService.GetByIdAsync(model.StorefrontId);
            if (storefront != null)
                model.StoreName = storefront.NameEn ?? storefront.NameAr;
        }
    }

    private async Task<CustomRequestCheckoutViewModel> BuildCheckoutViewModelAsync(
        CustomRequestDto dto,
        CustomRequestCheckoutViewModel? existing = null)
    {
        var hubs = (await hubConfigurationService.GetAllAsync())
            .Where(h => h.IsActive)
            .Select(h => new HubOptionViewModel { Id = h.Id, Name = $"{h.Name} ({h.GovernorateName})" })
            .ToList();

        return new CustomRequestCheckoutViewModel
        {
            CustomRequestId = dto.Id,
            StorefrontName = dto.StorefrontName,
            Description = dto.Description,
            Quantity = dto.Quantity,
            QuotePrice = dto.QuotePrice ?? 0m,
            QuotePrepDays = dto.QuotePrepDays ?? 1,
            DeliveryFee = DefaultDeliveryFee,
            CommissionRate = DefaultCommissionRate,
            HubId = existing?.HubId > 0 ? existing.HubId : (hubs.FirstOrDefault()?.Id ?? 0),
            IdempotencyKey = string.IsNullOrWhiteSpace(existing?.IdempotencyKey)
                ? Guid.NewGuid().ToString()
                : existing.IdempotencyKey,
            AvailableHubs = hubs
        };
    }

    private static List<IFormFile> CollectFiles(CustomRequestCreateViewModel model)
    {
        var result = new List<IFormFile>();
        if (model.ReferenceImages != null)
            result.AddRange(model.ReferenceImages.Where(f => f != null && f.Length > 0));
        if (model.Images != null)
            result.AddRange(model.Images.Where(f => f != null && f.Length > 0));
        return result;
    }

    private async Task<List<string>> SaveImagesAsync(List<IFormFile> files)
    {
        if (files.Count == 0)
            return new List<string>();

        if (files.Count > MaxImages)
            throw new InvalidOperationException("You can upload a maximum of 3 reference images.");

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "custom-requests");
        Directory.CreateDirectory(uploadDir);

        var savedPaths = new List<string>(files.Count);
        foreach (var file in files)
        {
            if (file.Length <= 0 || file.Length > MaxImageBytes)
                throw new ArgumentException("Each image must be between 1 byte and 5 MB.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var contentTypeValid = ext switch
            {
                ".jpg" or ".jpeg" => string.Equals(file.ContentType, "image/jpeg", StringComparison.OrdinalIgnoreCase),
                ".png" => string.Equals(file.ContentType, "image/png", StringComparison.OrdinalIgnoreCase),
                ".webp" => string.Equals(file.ContentType, "image/webp", StringComparison.OrdinalIgnoreCase),
                _ => false
            };

            if (!contentTypeValid)
                throw new ArgumentException("Only JPG, PNG, and WebP images are allowed.");

            await using var source = file.OpenReadStream();
            var signature = new byte[12];
            var bytesRead = await source.ReadAsync(signature.AsMemory(0, signature.Length));
            var validSignature = ext switch
            {
                ".jpg" or ".jpeg" => bytesRead >= 3 && signature[0] == 0xFF && signature[1] == 0xD8 && signature[2] == 0xFF,
                ".png" => bytesRead >= 8 && signature.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                ".webp" => bytesRead >= 12 && System.Text.Encoding.ASCII.GetString(signature, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(signature, 8, 4) == "WEBP",
                _ => false
            };

            if (!validSignature)
                throw new ArgumentException("The uploaded file content does not match a valid JPG, PNG, or WebP image.");

            source.Position = 0;
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadDir, fileName);
            await using (var destination = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await source.CopyToAsync(destination);
            }

            savedPaths.Add($"/uploads/custom-requests/{fileName}");
        }

        return savedPaths;
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
