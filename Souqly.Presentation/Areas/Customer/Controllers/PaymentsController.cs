using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/payments")]
public class PaymentsController(
    IPaymentService paymentService,
    IPaymentGateway paymentGateway,
    IOrderService orderService) : Controller
{
    private const string InitiateView = "~/Views/Areas/Customer/Views/Payments/Initiate.cshtml";
    private const string ResultView = "~/Views/Areas/Customer/Views/Payments/Result.cshtml";

    [HttpGet("{parentOrderId:int}/initiate")]
    public async Task<IActionResult> Initiate(int parentOrderId)
    {
        var userId = GetUserId();
        // Only the customer who owns the order may initiate a payment for it.
        var order = await orderService.GetOrderByIdAsync(parentOrderId, userId);
        if (order == null)
            return NotFound();

        var payment = await paymentService.GetPaymentByParentOrderAsync(parentOrderId);

        if (payment != null && (payment.Status == Souqly.Domain.Enums.PaymentStatus.Paid ||
            payment.Status == Souqly.Domain.Enums.PaymentStatus.Processing))
        {
            TempData["ErrorMessage"] = "A payment already exists for this order.";
            return RedirectToAction("Details", "Orders", new { area = "Customer", id = parentOrderId });
        }

        var viewModel = new PaymentInitiateViewModel
        {
            ParentOrderId = parentOrderId,
            PaymentMethod = Souqly.Domain.Enums.PaymentMethod.Online,
            Amount = 0
        };

        return View(InitiateView, viewModel);
    }

    [HttpPost("{parentOrderId:int}/initiate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Initiate(int parentOrderId, PaymentInitiateViewModel model)
    {
        var userId = GetUserId();

        if (!ModelState.IsValid)
            return View(InitiateView, model);

        try
        {
            // Amount is calculated from the order total in the service; never trust client-supplied amount.
            var dto = new CreatePaymentDto
            {
                ParentOrderId = parentOrderId,
                Method = model.PaymentMethod,
                Amount = model.Amount,
                Gateway = "Paymob"
            };

            var payment = await paymentService.CreatePaymentAsync(parentOrderId, userId, dto);

            if (payment.Method == Souqly.Domain.Enums.PaymentMethod.Online)
            {
                var callbackUrl = Url.Action("PaymobCallback", "Payments", new { area = "Customer" }, Request.Scheme) ?? string.Empty;
                var cancelUrl = Url.Action("Result", "Payments", new { area = "Customer", parentOrderId }, Request.Scheme) ?? string.Empty;

                var checkoutUrl = await paymentGateway.CreateCheckoutSessionAsync(
                    parentOrderId, payment.Amount, "EGP", callbackUrl, cancelUrl, userId.ToString());

                return Redirect(checkoutUrl);
            }

            TempData["SuccessMessage"] = "Payment recorded.";
            return RedirectToAction("Details", "Orders", new { area = "Customer", id = parentOrderId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(InitiateView, model);
        }
    }

    [HttpGet("result")]
    public async Task<IActionResult> Result(int parentOrderId)
    {
        var userId = GetUserId();
        // Only the customer who owns the order may view its payment result.
        var order = await orderService.GetOrderByIdAsync(parentOrderId, userId);
        if (order == null)
            return NotFound();

        var payment = await paymentService.GetPaymentByParentOrderAsync(parentOrderId);
        if (payment == null)
            return NotFound();

        var viewModel = new PaymentResultViewModel
        {
            ParentOrderId = parentOrderId,
            TransactionId = payment.TransactionId,
            Status = payment.Status,
            Amount = payment.Amount,
            Message = payment.Status == Souqly.Domain.Enums.PaymentStatus.Paid
                ? "Payment completed successfully."
                : "Payment was not completed."
        };

        return View(ResultView, viewModel);
    }

    [AllowAnonymous]
    [HttpPost("paymob-callback")]
    public async Task<IActionResult> PaymobCallback()
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync();

        var signature = Request.Query["hmac"].FirstOrDefault() ?? string.Empty;

        var callback = await paymentGateway.VerifyCallbackAsync(rawBody, signature);

        if (callback.Status == "invalid_signature")
        {
            return BadRequest("Invalid signature.");
        }

        await paymentService.ProcessPaymentCallbackAsync(callback);

        return Ok();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
