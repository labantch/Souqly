using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Gateways;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Enums;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/payments")]
public class PaymentsController(
    IPaymentService paymentService,
    IPaymentGateway paymentGateway,
    IOrderService orderService,
    ILogger<PaymentsController> logger) : Controller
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
        if (payment != null && payment.Status is PaymentStatus.Paid or PaymentStatus.Processing)
        {
            TempData["ErrorMessage"] = "A payment already exists for this order.";
            return RedirectToAction("Details", "Orders", new { area = "Customer", id = parentOrderId });
        }

        return View(InitiateView, new PaymentInitiateViewModel
        {
            ParentOrderId = parentOrderId,
            PaymentMethod = PaymentMethod.Online,
            Amount = order.GrandTotal
        });
    }

    [HttpPost("{parentOrderId:int}/initiate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Initiate(int parentOrderId, PaymentInitiateViewModel model)
    {
        var userId = GetUserId();
        model.ParentOrderId = parentOrderId;

        if (!ModelState.IsValid)
            return View(InitiateView, model);

        try
        {
            // Amount is calculated from the order total in the service; never trust client-supplied amount.
            var dto = new CreatePaymentDto
            {
                ParentOrderId = parentOrderId,
                Method = PaymentMethod.Online,
                Amount = model.Amount,
                Gateway = "Paymob"
            };

            var payment = await paymentService.CreatePaymentAsync(parentOrderId, userId, dto);
            var order = await orderService.GetOrderByIdAsync(parentOrderId, userId)
                ?? throw new KeyNotFoundException("Order not found.");

            // Paymob redirects the browser here after checkout; the server-to-server
            // webhook (configured in the Paymob dashboard) hits PaymobCallback.
            var callbackUrl = Url.Action("Result", "Payments",
                new { area = "Customer", parentOrderId }, Request.Scheme) ?? string.Empty;

            var session = await paymentGateway.CreateCheckoutSessionAsync(new PaymentCheckoutRequestDto
            {
                ParentOrderId = parentOrderId,
                Amount = payment.Amount,
                Currency = "EGP",
                CallbackUrl = callbackUrl,
                CancelUrl = callbackUrl,
                UserId = userId.ToString(),
                CustomerName = string.IsNullOrWhiteSpace(order.ContactName) ? User.Identity?.Name ?? "Customer" : order.ContactName,
                CustomerEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
                CustomerPhone = order.ContactPhone,
                ShippingAddress = order.ShippingAddress
            });

            // Store the Paymob order id so the webhook can be matched to this payment.
            await paymentService.AttachGatewayOrderAsync(payment.Id, session.PaymobOrderId);

            return Redirect(session.CheckoutUrl);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not start Paymob checkout for order {OrderId}.", parentOrderId);
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(InitiateView, model);
        }
    }

    // The order id is part of the path because Paymob appends its own query string
    // (success, order, hmac...) to the callback URL after checkout.
    [HttpGet("result/{parentOrderId:int}")]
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

        // Coming back from the hosted checkout: ask the gateway directly in case
        // its webhook has not reached us yet.
        if (payment.Status == PaymentStatus.Pending && !string.IsNullOrWhiteSpace(payment.PaymobOrderId))
        {
            try
            {
                var gatewayStatus = await paymentGateway.GetPaymentStatusAsync(payment.PaymobOrderId);
                if (string.Equals(gatewayStatus, "paid", StringComparison.OrdinalIgnoreCase))
                {
                    await paymentService.MarkPaidByGatewayOrderAsync(payment.PaymobOrderId);
                    payment = await paymentService.GetPaymentByParentOrderAsync(parentOrderId) ?? payment;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not verify the gateway status for order {OrderId}.", parentOrderId);
            }
        }

        var viewModel = new PaymentResultViewModel
        {
            ParentOrderId = parentOrderId,
            TransactionId = payment.TransactionId,
            Status = payment.Status,
            Amount = payment.Amount,
            Message = payment.Status switch
            {
                PaymentStatus.Paid => "Payment completed successfully.",
                PaymentStatus.Processing => "Your payment is being processed. This page updates once Paymob confirms it.",
                _ => "Payment was not completed. You can try again from your order page."
            }
        };

        return View(ResultView, viewModel);
    }

    [AllowAnonymous]
    [HttpPost("paymob-callback")]
    public async Task<IActionResult> PaymobCallback()
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync();

        // Paymob sends the HMAC in the query string; Kashier sends it as a header.
        var signature = Request.Query["hmac"].FirstOrDefault()
            ?? Request.Headers["x-kashier-signature"].FirstOrDefault()
            ?? string.Empty;

        var callback = await paymentGateway.VerifyCallbackAsync(rawBody, signature);

        if (callback.Status == "invalid_signature")
        {
            logger.LogWarning("Rejected Paymob callback with an invalid HMAC signature.");
            return BadRequest("Invalid signature.");
        }

        var processed = await paymentService.ProcessPaymentCallbackAsync(callback);
        if (!processed)
        {
            // Unknown payment or mismatched amount: let Paymob retry and keep an audit trail.
            logger.LogWarning(
                "Paymob callback for transaction {TransactionId} / order {OrderId} did not match any payment.",
                callback.TransactionId, callback.OrderId);
            return NotFound();
        }

        return Ok();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
