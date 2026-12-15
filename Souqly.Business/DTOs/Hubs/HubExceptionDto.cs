using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Hubs;

public sealed record HubExceptionDto(
    int ReceiptId,
    int SellerOrderId,
    string OrderReference,
    int HubId,
    HubReceiptStatus Status,
    string? CheckReason,
    DateTime? CheckedAt,
    DateTime CreatedAt,
    HubExceptionDecision AdminDecision,
    DateTime? ReplacementDeadline,
    IReadOnlyList<string> PhotoPaths);
