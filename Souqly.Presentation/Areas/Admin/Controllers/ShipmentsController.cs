using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Administrator")]
[Route("admin/shipments")]
public class ShipmentsController(
    IShipmentService shipmentService) : Controller
{
    private const string IndexView = "~/Views/Areas/Admin/Views/Shipments/Index.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var shipments = await shipmentService.GetAllShipmentsAsync();

        var viewModels = shipments.Select(s => new ShipmentViewModel
        {
            Id = s.Id,
            SellerOrderId = s.SellerOrderId,
            TrackingNumber = s.TrackingNumber,
            Carrier = s.Carrier,
            Status = s.Status,
            ShippedAt = s.ShippedAt,
            DeliveredAt = s.DeliveredAt,
            DeliveryFee = s.DeliveryFee,
            RecipientName = s.RecipientName,
            CreatedAt = s.CreatedAt
        }).ToList();

        return View(IndexView, viewModels);
    }
}
