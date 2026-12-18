using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.DataAccess.Services.Payments;
using Souqly.Domain.Enums;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.Controllers;

[Authorize]
[Route("checkout")]
public class CheckoutController(
    ICartService cartService,
    IOrderService orderService,
    IHubConfigurationService hubConfigurationService,
    IWebHostEnvironment environment,
    IOptions<PaymobSettings> paymobOptions,
    IOptions<KashierSettings> kashierOptions,
    IPlatformAdminService platformSettings,
    IPaymentService paymentService) : Controller
{
    private bool AnyGatewayConfigured =>
        paymobOptions.Value.IsConfigured || kashierOptions.Value.IsConfigured;

    // Sandbox (card-less) confirmation is only available in Development and only while
    // no payment gateway is configured, so a customer can never mark an online order as
    // paid without a real gateway payment once keys are present.
    private bool IsSandboxPaymentEnabled => environment.IsDevelopment() && !AnyGatewayConfigured;

    // Used when the admin has not saved the matching SystemSetting yet.
    private const decimal DefaultDeliveryFeePerSeller = 50m;
    private const decimal DefaultCommissionRate = 0.10m;

    private sealed record CheckoutFees(decimal DeliveryFeePerSeller, decimal CommissionRate);

    private async Task<CheckoutFees> GetCheckoutFeesAsync(CancellationToken ct = default)
    {
        var settings = await platformSettings.GetSettingsAsync(ct);

        decimal Read(string key, decimal fallback)
        {
            var raw = settings.FirstOrDefault(s => s.Key == key)?.Value;
            return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0m
                ? value
                : fallback;
        }

        return new CheckoutFees(
            Read("Checkout.DeliveryFeePerSeller", DefaultDeliveryFeePerSeller),
            Math.Clamp(Read("Checkout.CommissionRate", DefaultCommissionRate), 0m, 1m));
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var model = await BuildCheckoutViewModelAsync(userId);
        if (model == null)
            return RedirectToAction("Index", "Cart");

        return View(model);
    }

    [HttpPost("place-order")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel input)
    {
        var userId = GetUserId();

        if (!ModelState.IsValid)
        {
            var rebuilt = await BuildCheckoutViewModelAsync(userId, input);
            if (rebuilt == null)
                return RedirectToAction("Index", "Cart");

            return View("Index", rebuilt);
        }

        try
        {
            var cartDto = await cartService.GetCartAsync(userId);
            if (!cartDto.Items.Any())
                return RedirectToAction("Index", "Cart");

            var fees = await GetCheckoutFeesAsync();

            var createDto = new CreateOrderDto
            {
                IdempotencyKey = input.IdempotencyKey,
                PaymentMethod = input.PaymentMethod,
                HubId = input.HubId,
                DeliveryFee = fees.DeliveryFeePerSeller,
                CommissionRate = fees.CommissionRate,
                DepositAmount = 0m,
                ContactName = input.FullName,
                ContactPhone = input.Phone,
                ShippingAddress = input.Address
            };

            var orderId = await orderService.CreateOrderAsync(userId, createDto);

            if (input.PaymentMethod == PaymentMethod.Online)
                return RedirectToAction(nameof(PaymentPending), new { orderId });

            TempData["SuccessMessage"] = "Your COD order has been placed and sent to the seller(s).";
            return RedirectToAction(nameof(OrderConfirmed), new { orderId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var rebuilt = await BuildCheckoutViewModelAsync(userId, input);
            if (rebuilt == null)
                return RedirectToAction("Index", "Cart");

            return View("Index", rebuilt);
        }
    }

    [HttpGet("payment-pending/{orderId:int}")]
    public async Task<IActionResult> PaymentPending(int orderId)
    {
        var userId = GetUserId();
        var order = await orderService.GetOrderByIdAsync(orderId, userId);
        if (order == null)
            return NotFound();

        var viewModel = OrderViewModelMapper.ToOrderDetailViewModel(order);
        var gatewayReady = AnyGatewayConfigured;

        if (viewModel.HasAwaitingPayment && gatewayReady)
        {
            // A payment gateway is configured: continue with the verified online checkout session.
            return RedirectToAction("Initiate", "Payments", new { area = "Customer", parentOrderId = orderId });
        }

        ViewBag.PaymentGatewayNotice = !gatewayReady
            ? "Online payment is not configured yet, so the order cannot be paid online right now."
            : null;
        if (IsSandboxPaymentEnabled)
        {
            ViewBag.PaymentGatewayNotice =
                "Sandbox payment confirmation is active because Paymob credentials are not configured.";
        }

        ViewBag.IsSandboxPaymentEnabled = IsSandboxPaymentEnabled;
        return View("PaymentResult", viewModel);
    }

    [HttpPost("confirm-payment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment([FromForm] ConfirmOnlinePaymentViewModel model)
    {
        // Never allow a customer to self-confirm a payment outside Development.
        if (!IsSandboxPaymentEnabled)
            return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Invalid order reference.";
            return RedirectToAction("Index", "Orders", new { area = "Customer" });
        }

        var userId = GetUserId();
        try
        {
            // Records the Payment as Paid and releases the seller orders, like a verified callback.
            await paymentService.ConfirmSandboxPaymentAsync(model.OrderId, userId);
            TempData["SuccessMessage"] = "Online payment confirmed! Your order has been sent to the seller.";
            return RedirectToAction(nameof(OrderConfirmed), new { orderId = model.OrderId });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(PaymentPending), new { orderId = model.OrderId });
        }
    }

    [HttpPost("fail-payment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FailPayment([FromForm] ConfirmOnlinePaymentViewModel model)
    {
        // Development-only simulation of a declined/failed online payment.
        if (!IsSandboxPaymentEnabled)
            return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Invalid order reference.";
            return RedirectToAction("Index", "Orders", new { area = "Customer" });
        }

        var userId = GetUserId();
        try
        {
            await paymentService.FailSandboxPaymentAsync(model.OrderId, userId);
            TempData["ErrorMessage"] = "Payment failed (sandbox). The order is still awaiting payment - you can retry.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(PaymentPending), new { orderId = model.OrderId });
    }

    [HttpGet("confirmed/{orderId:int}")]
    public async Task<IActionResult> OrderConfirmed(int orderId)
    {
        var userId = GetUserId();
        var order = await orderService.GetOrderByIdAsync(orderId, userId);
        if (order == null)
            return NotFound();

        var viewModel = OrderViewModelMapper.ToOrderDetailViewModel(order);
        ViewBag.IsPendingPayment = false;
        ViewBag.Message = "Your order has been placed successfully!";
        return View("PaymentResult", viewModel);
    }

    private async Task<CheckoutViewModel?> BuildCheckoutViewModelAsync(Guid userId, CheckoutViewModel? existing = null)
    {
        var cartDto = await cartService.GetCartAsync(userId);
        if (!cartDto.Items.Any())
            return null;

        var hubs = (await hubConfigurationService.GetAllAsync())
            .Where(h => h.IsActive)
            .Select(h => new HubOptionViewModel { Id = h.Id, Name = $"{h.Name} ({h.GovernorateName})" })
            .ToList();

        var fees = await GetCheckoutFeesAsync();

        var groups = cartDto.Items
            .GroupBy(i => i.StorefrontId)
            .Select(g =>
            {
                var subtotal = g.Sum(x => x.Subtotal);
                var sellerTotal = subtotal + fees.DeliveryFeePerSeller;
                var deposit = 0m;
                var maxPrep = g.Max(x => Math.Max(1, x.PrepDays));
                var eddStart = DateTime.UtcNow.Date.AddDays(maxPrep + 3);
                return new CheckoutStorefrontGroupViewModel
                {
                    StorefrontId = g.Key,
                    StorefrontName = g.First().StorefrontName ?? $"Storefront #{g.Key}",
                    Subtotal = subtotal,
                    DeliveryFee = fees.DeliveryFeePerSeller,
                    DepositAmount = deposit,
                    CodBalance = sellerTotal - deposit,
                    MaxPrepDays = maxPrep,
                    EstimatedDeliveryStart = eddStart,
                    EstimatedDeliveryEnd = eddStart.AddDays(1),
                    Items = g.Select(item => new CartItemViewModel
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    }).ToList()
                };
            })
            .ToList();

        var totalDelivery = groups.Count * fees.DeliveryFeePerSeller;

        var paymentMethod = existing?.PaymentMethod ?? PaymentMethod.Online;
        var selectedHubId = existing?.HubId > 0 ? existing.HubId : (hubs.FirstOrDefault()?.Id ?? 0);

        return new CheckoutViewModel
        {
            CartItems = cartDto.Items.Select(item => new CartItemViewModel
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            }).ToList(),
            StorefrontGroups = groups,
            AvailableHubs = hubs,
            Subtotal = cartDto.TotalPrice,
            DeliveryFee = totalDelivery,
            CommissionRate = fees.CommissionRate,
            DepositAmount = 0m,
            Total = cartDto.TotalPrice + totalDelivery,
            PaymentMethod = paymentMethod,
            HubId = selectedHubId,
            FullName = existing?.FullName ?? string.Empty,
            Phone = existing?.Phone ?? string.Empty,
            Address = existing?.Address ?? string.Empty,
            IdempotencyKey = string.IsNullOrWhiteSpace(existing?.IdempotencyKey)
                ? Guid.NewGuid().ToString()
                : existing.IdempotencyKey
        };
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
