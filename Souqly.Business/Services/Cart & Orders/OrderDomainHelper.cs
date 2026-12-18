using Souqly.Business.DTOs.Orders;
using Souqly.Business.Services.Hubs;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Cart___Orders;

internal static class OrderDomainHelper
{
    public static string GenerateReference(string prefix)
    {
        return $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
    }

    public static ParentOrderStatus DeriveParentOrderStatus(IEnumerable<SellerOrder> sellerOrders)
    {
        var statuses = sellerOrders.Select(so => so.Status).ToList();
        if (statuses.Count == 0)
            return ParentOrderStatus.Open;

        if (statuses.All(s => s == SellerOrderStatus.Cancelled))
            return ParentOrderStatus.Cancelled;

        if (statuses.All(s => s == SellerOrderStatus.Completed))
            return ParentOrderStatus.Completed;

        if (statuses.Any(s => s == SellerOrderStatus.Completed))
            return ParentOrderStatus.PartiallyCompleted;

        return ParentOrderStatus.Open;
    }

    public static void RecalculateParentOrder(ParentOrder parentOrder)
    {
        parentOrder.Status = DeriveParentOrderStatus(parentOrder.SellerOrders);
        var activeDates = parentOrder.SellerOrders
            .Where(so => so.Status != SellerOrderStatus.Cancelled && so.EstimatedDeliveryDate.HasValue)
            .Select(so => so.EstimatedDeliveryDate!.Value)
            .ToList();

        if (activeDates.Count > 0)
            parentOrder.EstimatedDeliveryDate = activeDates.Max();
    }

    public static (DateTime EstimatedDeliveryDate, DateTime HandInDate) CalculateDeliveryDates(
        DateTime acceptDateUtc,
        int prepDays,
        Hub? hub,
        int inboundDays = 1,
        int outboundDays = 1)
    {
        var prepDeadline = DateOnly.FromDateTime(acceptDateUtc.Date).AddDays(Math.Max(1, prepDays));
        var handInDate = prepDeadline.AddDays(Math.Max(0, inboundDays));

        DateOnly afterHub;
        if (hub != null)
        {
            var holidays = hub.Holidays?.Select(h => h.Date).ToHashSet();
            afterHub = HubWorkingCalendar.AddWorkingDays(
                handInDate,
                Math.Max(1, hub.HandlingDays),
                hub.WorkingDays,
                hub.ClosedDays,
                holidays);
        }
        else
        {
            afterHub = handInDate.AddDays(1);
        }

        var edd = afterHub.AddDays(Math.Max(0, outboundDays));
        return (edd.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), handInDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }

    public static OrderDto MapToOrderDto(
        ParentOrder parentOrder,
        IReadOnlyDictionary<int, List<OrderStatusHistory>>? historiesBySellerOrder = null,
        IReadOnlyDictionary<int, List<CancellationRequest>>? cancellationsBySellerOrder = null)
    {
        return new OrderDto
        {
            Id = parentOrder.Id,
            Reference = parentOrder.Reference,
            GrandTotal = parentOrder.GrandTotal,
            Status = parentOrder.Status,
            EstimatedDeliveryDate = parentOrder.EstimatedDeliveryDate,
            CreatedAt = parentOrder.CreatedAt,
            ContactName = parentOrder.ContactName,
            ContactPhone = parentOrder.ContactPhone,
            ShippingAddress = parentOrder.ShippingAddress,
            SellerOrders = parentOrder.SellerOrders
                .OrderBy(so => so.Id)
                .Select(so => MapToSellerOrderDto(
                    so,
                    historiesBySellerOrder != null && historiesBySellerOrder.TryGetValue(so.Id, out var h) ? h : null,
                    cancellationsBySellerOrder != null && cancellationsBySellerOrder.TryGetValue(so.Id, out var c) ? c : null))
                .ToList()
        };
    }

    public static SellerOrderDto MapToSellerOrderDto(
        SellerOrder so,
        IEnumerable<OrderStatusHistory>? histories = null,
        IEnumerable<CancellationRequest>? cancellations = null)
    {
        return new SellerOrderDto
        {
            Id = so.Id,
            ParentOrderId = so.ParentOrderId,
            Reference = so.Reference,
            StorefrontId = so.StorefrontId,
            StorefrontName = so.Storefront != null ? (so.Storefront.NameEn ?? so.Storefront.NameAr) : null,
            HubId = so.HubId,
            HubName = so.Hub?.Name,
            CustomRequestId = so.CustomRequestId,
            Status = so.Status,
            PaymentMethod = so.PaymentMethod,
            Subtotal = so.Subtotal,
            DeliveryFee = so.DeliveryFee,
            DepositAmount = so.DepositAmount,
            CodBalance = so.CodBalance,
            CommissionAmount = so.CommissionAmount,
            PrepDays = so.PrepDays,
            AcceptedAt = so.AcceptedAt,
            EstimatedDeliveryDate = so.EstimatedDeliveryDate,
            HandInDate = so.HandInDate,
            LateFlaggedAt = so.LateFlaggedAt,
            PaymentExpiresAt = so.PaymentExpiresAt,
            CompletedAt = so.CompletedAt,
            SellerCourierName = so.SellerCourierName,
            SellerTrackingRef = so.SellerTrackingRef,
            OrderItems = so.OrderItems.Select(oi => new OrderItemDto
            {
                ProductId = oi.ProductId ?? 0,
                ProductName = oi.ProductNameSnapshot,
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPriceSnapshot,
                Subtotal = oi.UnitPriceSnapshot * oi.Quantity
            }).ToList(),
            StatusHistory = histories?.Select(h => new OrderStatusHistoryDto
            {
                Id = h.Id,
                SellerOrderId = h.SellerOrderId,
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                ChangedByUserId = h.ChangedByUserId,
                Reason = h.Reason,
                At = h.At
            }).ToList() ?? new List<OrderStatusHistoryDto>(),
            CancellationRequests = cancellations?.Select(MapToCancellationDto).ToList() ?? new List<CancellationRequestDto>()
        };
    }

    public static CancellationRequestDto MapToCancellationDto(CancellationRequest c)
    {
        return new CancellationRequestDto
        {
            Id = c.Id,
            SellerOrderId = c.SellerOrderId,
            RequestedByUserId = c.RequestedByUserId,
            Reason = c.Reason,
            Status = c.Status,
            DecidedByUserId = c.DecidedByUserId,
            DecisionReason = c.DecisionReason,
            CreatedAt = c.CreatedAt,
            DecidedAt = c.DecidedAt,
            RestockOutcome = c.RestockOutcome,
            ParentOrderId = c.SellerOrder?.ParentOrderId ?? 0,
            SellerOrderReference = c.SellerOrder?.Reference,
            SellerOrderStatus = c.SellerOrder?.Status
        };
    }

    public static CustomRequestDto MapToCustomRequestDto(CustomRequest cr, int? convertedParentOrderId = null)
    {
        return new CustomRequestDto
        {
            Id = cr.Id,
            CustomerId = cr.CustomerId,
            StorefrontId = cr.StorefrontId,
            ProductId = cr.ProductId,
            Description = cr.Description,
            Quantity = cr.Quantity,
            WantedByDate = cr.WantedByDate,
            Status = cr.Status,
            QuotePrice = cr.QuotePrice,
            QuotePrepDays = cr.QuotePrepDays,
            DeclineReason = cr.DeclineReason,
            SubmittedAt = cr.SubmittedAt,
            ResponseDueAt = cr.ResponseDueAt,
            QuoteValidUntil = cr.QuoteValidUntil,
            StorefrontName = cr.Storefront != null ? (cr.Storefront.NameEn ?? cr.Storefront.NameAr) : null,
            ProductName = cr.Product != null ? (cr.Product.NameEn ?? cr.Product.NameAr) : null,
            ConvertedParentOrderId = convertedParentOrderId,
            ImagePaths = cr.CustomRequestImages.Select(i => i.Path).ToList()
        };
    }
}
