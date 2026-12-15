using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Hubs;

// Deliberately contains no prices, commission, earnings, or payment fields.
public sealed record HubReceiptDto(
    int SellerOrderId,
    string OrderReference,
    string SellerName,
    HubReceiptStatus ReceiptStatus,
    int? ReceivedItemCount,
    bool? OuterPackageIntact,
    DateTime? ReceivedAt,
    DateTime? CheckedAt,
    DateTime? PackedAt,
    DateTime? ReadyForDispatchAt,
    DateTime? DispatchedAt,
    string? CheckReason);
