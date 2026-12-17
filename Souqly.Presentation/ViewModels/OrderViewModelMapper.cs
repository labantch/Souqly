using Souqly.Business.DTOs.Orders;
using Souqly.Presentation.ViewModels.CustomRequests;
using Souqly.Presentation.ViewModels.Orders;

namespace Souqly.Presentation.ViewModels;

internal static class OrderViewModelMapper
{
    public static OrderDetailViewModel ToOrderDetailViewModel(OrderDto order) => new()
    {
        Id = order.Id,
        Reference = order.Reference,
        GrandTotal = order.GrandTotal,
        Status = order.Status,
        EstimatedDeliveryDate = order.EstimatedDeliveryDate,
        CreatedAt = order.CreatedAt,
        SellerOrders = order.SellerOrders.Select(ToSellerOrderDetailViewModel).ToList()
    };

    public static SellerOrderDetailViewModel ToSellerOrderDetailViewModel(SellerOrderDto so) => new()
    {
        Id = so.Id,
        ParentOrderId = so.ParentOrderId,
        Reference = so.Reference,
        StorefrontId = so.StorefrontId,
        StorefrontName = so.StorefrontName,
        HubId = so.HubId,
        HubName = so.HubName,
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
        OrderItems = so.OrderItems.Select(oi => new OrderItemDetailViewModel
        {
            ProductId = oi.ProductId,
            ProductName = oi.ProductName,
            Quantity = oi.Quantity,
            UnitPrice = oi.UnitPrice
        }).ToList(),
        StatusHistory = so.StatusHistory.Select(h => new OrderStatusHistoryViewModel
        {
            Id = h.Id,
            SellerOrderId = h.SellerOrderId,
            FromStatus = h.FromStatus,
            ToStatus = h.ToStatus,
            Reason = h.Reason,
            At = h.At
        }).ToList(),
        CancellationRequests = so.CancellationRequests.Select(ToCancellationItemViewModel).ToList()
    };

    public static CancellationRequestItemViewModel ToCancellationItemViewModel(CancellationRequestDto cr) => new()
    {
        Id = cr.Id,
        SellerOrderId = cr.SellerOrderId,
        ParentOrderId = cr.ParentOrderId,
        SellerOrderReference = cr.SellerOrderReference,
        SellerOrderStatus = cr.SellerOrderStatus,
        Reason = cr.Reason,
        Status = cr.Status,
        DecisionReason = cr.DecisionReason,
        RestockOutcome = cr.RestockOutcome,
        CreatedAt = cr.CreatedAt,
        DecidedAt = cr.DecidedAt
    };

    public static CustomRequestDetailViewModel ToCustomRequestDetailViewModel(CustomRequestDto dto) => new()
    {
        Id = dto.Id,
        CustomerId = dto.CustomerId,
        StorefrontId = dto.StorefrontId,
        StorefrontName = dto.StorefrontName,
        ProductId = dto.ProductId,
        ProductName = dto.ProductName,
        Description = dto.Description,
        Quantity = dto.Quantity,
        WantedByDate = dto.WantedByDate,
        Status = dto.Status,
        QuotePrice = dto.QuotePrice,
        QuotePrepDays = dto.QuotePrepDays,
        DeclineReason = dto.DeclineReason,
        SubmittedAt = dto.SubmittedAt,
        ResponseDueAt = dto.ResponseDueAt,
        QuoteValidUntil = dto.QuoteValidUntil,
        ConvertedParentOrderId = dto.ConvertedParentOrderId,
        ImagePaths = dto.ImagePaths.ToList()
    };
}
