using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/payments")]
public class PaymentsController(
    IPaymentService paymentService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Payments/Index.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var payments = await paymentService.GetAllPaymentsAsync();

        var viewModels = payments.Select(p => new PaymentListViewModel
        {
            Id = p.Id,
            ParentOrderId = p.ParentOrderId,
            OrderReference = $"SOQ-{p.ParentOrderId}",
            Method = p.Method,
            Amount = p.Amount,
            Status = p.Status,
            CreatedAt = p.CreatedAt,
            PaidAt = p.PaidAt
        }).ToList();

        return View(IndexView, viewModels);
    }
}
