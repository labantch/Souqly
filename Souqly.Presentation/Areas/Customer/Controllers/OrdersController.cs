using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.DTOs.Orders;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Enums;
using Souqly.Presentation.ViewModels;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/orders")]
public class OrdersController(
    IOrderService orderService,
    ICancellationService cancellationService,
    IShipmentService shipmentService) : Controller
{
    private const string IndexView = "~/Views/Areas/Customer/Views/Orders/Index.cshtml";
    private const string DetailsView = "~/Views/Areas/Customer/Views/Orders/Details.cshtml";
    private const string CancelView = "~/Views/Areas/Customer/Views/Orders/Cancel.cshtml";
    private const string TrackView = "~/Views/Areas/Customer/Views/Orders/Track.cshtml";
    private const string ShipmentsView = "~/Views/Areas/Customer/Views/Orders/Shipments.cshtml";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetUserId();
        var orders = await orderService.GetCustomerOrdersAsync(userId);
        var viewModels = orders.Select(OrderViewModelMapper.ToOrderDetailViewModel).ToList();
        return View(IndexView, viewModels);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var order = await orderService.GetOrderByIdAsync(id, userId);
        if (order == null)
            return NotFound();

        return View(DetailsView, OrderViewModelMapper.ToOrderDetailViewModel(order));
    }

    [HttpGet("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var sellerOrder = await FindCustomerSellerOrderAsync(id, userId);
        if (sellerOrder == null)
            return NotFound();

        var viewModel = new CancellationRequestViewModel
        {
            SellerOrderId = sellerOrder.Id,
            ParentOrderId = sellerOrder.ParentOrderId,
            OrderReference = sellerOrder.Reference,
            SellerOrderStatus = sellerOrder.Status
        };

        return View(CancelView, viewModel);
    }

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitCancellation(int id, CancellationRequestViewModel model)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var sellerOrder = await FindCustomerSellerOrderAsync(id, userId);
        if (sellerOrder == null)
            return NotFound();

        model.SellerOrderId = sellerOrder.Id;
        model.ParentOrderId = sellerOrder.ParentOrderId;
        model.OrderReference = sellerOrder.Reference;
        model.SellerOrderStatus = sellerOrder.Status;

        if (!ModelState.IsValid)
            return View(CancelView, model);

        try
        {
            if (sellerOrder.Status == SellerOrderStatus.Pending)
            {
                await orderService.CustomerCancelPendingSellerOrderAsync(id, userId, model.Reason);
                TempData["SuccessMessage"] = "Order cancelled.";
            }
            else
            {
                var dto = new CancellationRequestDto
                {
                    SellerOrderId = id,
                    RequestedByUserId = userId,
                    Reason = model.Reason
                };
                await cancellationService.RequestCancellationAsync(userId, dto);
                TempData["SuccessMessage"] = "Cancellation request submitted to the seller.";
            }

            return RedirectToAction(nameof(Details), new { id = sellerOrder.ParentOrderId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(CancelView, model);
        }
    }

    [HttpPost("cancellation/{cancellationRequestId:int}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawCancellation(int cancellationRequestId, [FromForm] CancellationFollowUpViewModel model)
    {
        if (!ModelState.IsValid || cancellationRequestId <= 0)
        {
            TempData["ErrorMessage"] = "Invalid cancellation withdrawal request.";
            return RedirectToAction(nameof(Index));
        }

        var userId = GetUserId();
        try
        {
            await cancellationService.WithdrawCancellationAsync(cancellationRequestId, userId);
            TempData["SuccessMessage"] = "Cancellation request withdrawn.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = model.ParentOrderId });
    }

    [HttpPost("cancellation/{cancellationRequestId:int}/escalate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EscalateCancellation(int cancellationRequestId, [FromForm] CancellationFollowUpViewModel model)
    {
        if (!ModelState.IsValid || cancellationRequestId <= 0)
        {
            TempData["ErrorMessage"] = "Invalid escalation request.";
            return RedirectToAction(nameof(Index));
        }

        var userId = GetUserId();
        try
        {
            await cancellationService.EscalateCancellationAsync(cancellationRequestId, userId);
            TempData["SuccessMessage"] = "Cancellation request escalated to an administrator.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = model.ParentOrderId });
    }

    [HttpGet("{id:int}/track")]
    public async Task<IActionResult> Track(int id)
    {
        if (id <= 0) return NotFound();

        var userId = GetUserId();
        var order = await orderService.GetOrderByIdAsync(id, userId);
        if (order == null)
            return NotFound();

        var viewModel = OrderViewModelMapper.ToOrderDetailViewModel(order);

        // Delivery-provider shipments per seller order, with their status timeline.
        var shipments = new Dictionary<int, ShipmentDto>();
        var shipmentHistory = new Dictionary<int, IReadOnlyList<ShipmentStatusHistoryDto>>();
        foreach (var sellerOrder in viewModel.SellerOrders)
        {
            var shipment = await shipmentService.GetShipmentBySellerOrderAsync(sellerOrder.Id);
            if (shipment == null) continue;

            shipments[sellerOrder.Id] = shipment;
            shipmentHistory[sellerOrder.Id] = await shipmentService.GetShipmentStatusHistoryAsync(shipment.Id);
        }

        ViewBag.Shipments = shipments;
        ViewBag.ShipmentHistory = shipmentHistory;

        return View(TrackView, viewModel);
    }

    [HttpGet("shipments")]
    public async Task<IActionResult> Shipments()
    {
        var userId = GetUserId();
        var orders = await orderService.GetCustomerOrdersAsync(userId);

        var sellerOrders = orders
            .SelectMany(order => order.SellerOrders.Select(sellerOrder => (Order: order, SellerOrder: sellerOrder)))
            .GroupBy(pair => pair.SellerOrder.Id)
            .ToDictionary(group => group.Key, group => group.First());

        var shipments = (await shipmentService.GetAllShipmentsAsync())
            .Where(shipment => sellerOrders.ContainsKey(shipment.SellerOrderId))
            .OrderByDescending(shipment => shipment.CreatedAt)
            .ToList();

        var items = new List<CustomerShipmentViewModel>();
        foreach (var shipment in shipments)
        {
            var linked = sellerOrders[shipment.SellerOrderId];
            items.Add(new CustomerShipmentViewModel
            {
                Shipment = shipment,
                OrderReference = linked.Order.Reference,
                SellerOrderReference = linked.SellerOrder.Reference,
                StorefrontName = linked.SellerOrder.StorefrontName,
                ParentOrderId = linked.Order.Id,
                History = await shipmentService.GetShipmentStatusHistoryAsync(shipment.Id)
            });
        }

        return View(ShipmentsView, items);
    }

    private async Task<SellerOrderDto?> FindCustomerSellerOrderAsync(int sellerOrderId, Guid customerId)
    {
        var orders = await orderService.GetCustomerOrdersAsync(customerId);
        return orders.SelectMany(o => o.SellerOrders).FirstOrDefault(so => so.Id == sellerOrderId);
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
