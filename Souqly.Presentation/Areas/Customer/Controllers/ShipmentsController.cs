using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/shipments")]
public class ShipmentsController(
    IShipmentService shipmentService) : Controller
{
    private const string TrackView = "~/Views/Areas/Customer/Views/Shipments/Track.cshtml";

    [HttpGet("{shipmentId:int}/track")]
    public async Task<IActionResult> Track(int shipmentId)
    {
        var shipment = await shipmentService.GetShipmentByIdAsync(shipmentId);
        if (shipment == null)
            return NotFound();

        var histories = await shipmentService.GetShipmentStatusHistoryAsync(shipmentId);

        var viewModel = new ShipmentTrackingViewModel
        {
            ShipmentId = shipment.Id,
            TrackingNumber = shipment.TrackingNumber,
            Status = shipment.Status,
            ShippedAt = shipment.ShippedAt,
            EstimatedDeliveryAt = shipment.EstimatedDeliveryAt,
            DeliveredAt = shipment.DeliveredAt,
            Histories = histories.Select(h => new ShipmentStatusHistoryViewModel
            {
                Status = h.Status,
                Location = h.Location,
                Note = h.Note,
                CreatedAt = h.CreatedAt
            }).ToList()
        };

        return View(TrackView, viewModel);
    }
}
