using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Presentation.ViewModels.Fulfillment;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = Souqly.Domain.Constants.AppRoles.Seller)]
[Route("seller/shipments")]
public class ShipmentsController(
    IShipmentService shipmentService,
    ISellerOrderService sellerOrderService) : Controller
{
    private const string IndexView = "~/Views/Areas/Seller/Views/Shipments/Index.cshtml";
    private const string UpdateStatusView = "~/Views/Areas/Seller/Views/Shipments/UpdateStatus.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var sellerOrders = await sellerOrderService.GetSellerOrdersAsync(userId);
        var byId = sellerOrders.ToDictionary(o => o.Id);

        var rows = (await shipmentService.GetAllShipmentsAsync())
            .Where(s => byId.ContainsKey(s.SellerOrderId))
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => (Shipment: s, OrderReference: byId[s.SellerOrderId].Reference))
            .ToList();

        return View(IndexView, rows);
    }

    [HttpGet("{shipmentId:int}/update-status")]
    public async Task<IActionResult> UpdateStatus(int shipmentId)
    {
        var shipment = await shipmentService.GetShipmentByIdAsync(shipmentId);
        if (shipment == null)
            return NotFound();

        // Verify the shipment belongs to a seller order owned by the current seller.
        var owned = await sellerOrderService.GetSellerOrderByIdAsync(shipment.SellerOrderId, GetUserId());
        if (owned == null)
            return NotFound();

        var viewModel = new UpdateShipmentStatusViewModel
        {
            ShipmentId = shipment.Id,
            Status = shipment.Status
        };

        return View(UpdateStatusView, viewModel);
    }

    [HttpPost("{shipmentId:int}/update-status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int shipmentId, UpdateShipmentStatusViewModel model)
    {
        if (!ModelState.IsValid)
            return View("~/Views/Areas/Seller/Views/Shipments/UpdateStatus.cshtml", model);

        var userId = GetUserId();
        var shipment = await shipmentService.GetShipmentByIdAsync(shipmentId);
        if (shipment == null)
            return NotFound();

        // Verify ownership before allowing any status change.
        var owned = await sellerOrderService.GetSellerOrderByIdAsync(shipment.SellerOrderId, userId);
        if (owned == null)
            return NotFound();

        try
        {
            await shipmentService.UpdateShipmentStatusAsync(new UpdateShipmentStatusDto
            {
                ShipmentId = model.ShipmentId,
                Status = model.Status,
                Location = model.Location,
                Note = model.Note,
                UpdatedByUserId = userId
            });

            TempData["SuccessMessage"] = "Shipment status updated.";
            return RedirectToAction("Details", "Orders", new { area = "Seller", id = shipment.SellerOrderId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("~/Views/Areas/Seller/Views/Shipments/UpdateStatus.cshtml", model);
        }
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
