using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/shipments")]
public class ShipmentsController(
    IShipmentService shipmentService,
    IOrderService orderService) : Controller
{
    private const string TrackView = "~/Views/Areas/Customer/Views/Shipments/Track.cshtml";

    [HttpGet("{shipmentId:int}/track")]
    public async Task<IActionResult> Track(int shipmentId)
    {
        var shipment = await shipmentService.GetShipmentByIdAsync(shipmentId);
        if (shipment == null)
            return NotFound();

        // Only the customer who owns the order may track its shipment.
        var userId = GetUserId();
        var orders = await orderService.GetCustomerOrdersAsync(userId);
        var ownsShipment = orders.Any(o => o.SellerOrders.Any(so => so.Id == shipment.SellerOrderId));
        if (!ownsShipment)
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

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
