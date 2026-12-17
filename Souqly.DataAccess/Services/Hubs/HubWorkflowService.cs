using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.Interfaces.Services;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services;
using Souqly.Business.Services.Hubs;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Enums;
using System.IO;

namespace Souqly.DataAccess.Services;

public sealed class HubWorkflowService(
    SouqlyDbContext db,
    IAuditLogService audit,
    INotificationService notifications,
    ILogger<HubWorkflowService> logger) : IHubWorkflowService
{
    public async Task<IReadOnlyList<HubReceiptDto>> GetInboxAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var hubId = await GetStaffHubIdAsync(userId, cancellationToken);
        var orders = await db.SellerOrders.AsNoTracking()
            .Where(order => order.HubId == hubId &&
                (order.Status == SellerOrderStatus.InboundToHub || order.Status == SellerOrderStatus.AtHub) &&
                !db.HubReceipts.Any(receipt => receipt.SellerOrderId == order.Id && receipt.Status == HubReceiptStatus.Dispatched))
            .Select(order => new
            {
                order.Id,
                order.Reference,
                SellerName = order.Storefront.NameEn,
                Receipt = db.HubReceipts.Where(receipt => receipt.SellerOrderId == order.Id)
                    .Select(receipt => new
                    {
                        receipt.Status,
                        receipt.ReceivedItemCount,
                        receipt.OuterPackageIntact,
                        receipt.ReceivedAt,
                        receipt.CheckedAt,
                        receipt.PackedAt,
                        receipt.ReadyForDispatchAt,
                        receipt.DispatchedAt,
                        receipt.CheckReason
                    }).FirstOrDefault()
            })
            .OrderBy(order => order.Id)
            .ToListAsync(cancellationToken);

        return orders.Select(order => new HubReceiptDto(
            order.Id, order.Reference, order.SellerName,
            order.Receipt?.Status ?? HubReceiptStatus.Expected,
            order.Receipt?.ReceivedItemCount, order.Receipt?.OuterPackageIntact,
            order.Receipt?.ReceivedAt, order.Receipt?.CheckedAt,
            order.Receipt?.PackedAt, order.Receipt?.ReadyForDispatchAt,
            order.Receipt?.DispatchedAt, order.Receipt?.CheckReason)).ToList();
    }

    public async Task<HubReceiptDto?> GetOrderAsync(Guid userId, int sellerOrderId, CancellationToken cancellationToken = default)
    {
        var hubId = await GetStaffHubIdAsync(userId, cancellationToken);
        var order = await db.SellerOrders.AsNoTracking()
            .Where(item => item.Id == sellerOrderId && item.HubId == hubId &&
                (item.Status == SellerOrderStatus.InboundToHub || item.Status == SellerOrderStatus.AtHub) &&
                !db.HubReceipts.Any(receipt => receipt.SellerOrderId == item.Id && receipt.Status == HubReceiptStatus.Dispatched))
            .Select(item => new
            {
                item.Id,
                item.Reference,
                SellerName = item.Storefront.NameEn,
                Receipt = db.HubReceipts.Where(receipt => receipt.SellerOrderId == item.Id)
                    .Select(receipt => new
                    {
                        receipt.Status,
                        receipt.ReceivedItemCount,
                        receipt.OuterPackageIntact,
                        receipt.ReceivedAt,
                        receipt.CheckedAt,
                        receipt.PackedAt,
                        receipt.ReadyForDispatchAt,
                        receipt.DispatchedAt,
                        receipt.CheckReason
                    }).FirstOrDefault()
            }).SingleOrDefaultAsync(cancellationToken);
        if (order is null) return null;
        return new HubReceiptDto(order.Id, order.Reference, order.SellerName,
            order.Receipt?.Status ?? HubReceiptStatus.Expected, order.Receipt?.ReceivedItemCount,
            order.Receipt?.OuterPackageIntact, order.Receipt?.ReceivedAt, order.Receipt?.CheckedAt,
            order.Receipt?.PackedAt, order.Receipt?.ReadyForDispatchAt,
            order.Receipt?.DispatchedAt, order.Receipt?.CheckReason);
    }

    public async Task ReceiveAsync(Guid userId, ReceiveHubOrderDto request, CancellationToken cancellationToken = default)
    {
        if (request.SellerOrderId <= 0) throw new ArgumentOutOfRangeException(nameof(request.SellerOrderId));
        if (request.ReceivedItemCount < 0) throw new ArgumentOutOfRangeException(nameof(request.ReceivedItemCount));
        var hubId = await GetStaffHubIdAsync(userId, cancellationToken);
        var order = await db.SellerOrders.Include(item => item.Storefront).Include(item => item.ParentOrder)
            .SingleOrDefaultAsync(item => item.Id == request.SellerOrderId && item.HubId == hubId, cancellationToken)
            ?? throw new KeyNotFoundException("The order does not belong to your hub.");

        var receipt = await db.HubReceipts.IgnoreQueryFilters().Include(item => item.StatusHistory)
            .SingleOrDefaultAsync(item => item.SellerOrderId == order.Id, cancellationToken);
        var isReplacement = receipt?.AdminDecision == HubExceptionDecision.Wait;
        if (order.Status != SellerOrderStatus.InboundToHub && !(isReplacement && order.Status == SellerOrderStatus.AtHub))
            throw new InvalidOperationException("Only inbound orders or approved replacement hand-ins can be received.");
        if (receipt is not null && receipt.HubId != hubId)
            throw new InvalidOperationException("The existing receipt belongs to another hub.");
        if (receipt is not null && receipt.Status != HubReceiptStatus.Expected)
            throw new InvalidOperationException("This order is not expected for receipt.");
        if (isReplacement && (!receipt!.ReplacementDeadline.HasValue || receipt.ReplacementDeadline.Value < DateTime.UtcNow))
            throw new InvalidOperationException("The replacement deadline has expired.");

        if (receipt is null)
        {
            receipt = new HubReceipt { SellerOrderId = order.Id, HubId = hubId };
            db.HubReceipts.Add(receipt);
        }
        receipt.ReceivedByUserId = userId;
        receipt.ReceivedItemCount = request.ReceivedItemCount;
        receipt.OuterPackageIntact = request.OuterPackageIntact;
        receipt.ReceivedAt = DateTime.UtcNow;
        receipt.CheckedAt = null;
        receipt.CheckedByUserId = null;
        receipt.CheckResult = null;
        receipt.PackedAt = null;
        receipt.ReadyForDispatchAt = null;
        receipt.DispatchedAt = null;
        receipt.CheckReason = CleanNotes(request.Notes);
        receipt.AdminDecision = HubExceptionDecision.None;
        receipt.ReplacementDeadline = null;
        receipt.DecidedByAdminId = null;
        receipt.DecidedAt = null;
        receipt.DecisionReason = null;
        ChangeStatus(receipt, HubReceiptStatus.Received, userId, request.Notes);
        order.Status = SellerOrderStatus.AtHub;
        AddPhotos(receipt, request.PhotoPaths, "Check");
        await audit.AddAsync(userId, "HubOrderReceived", "SellerOrder", order.Id.ToString(), receipt.CheckReason, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await NotifyPartiesSafelyAsync(order.Id, "Order received at hub", $"Order {order.Reference} has been received at the hub.", cancellationToken);
    }

    public async Task QualityCheckAsync(Guid userId, int sellerOrderId, QualityCheckHubOrderDto request, CancellationToken cancellationToken = default)
    {
        var receipt = await GetReceiptForStaffAsync(userId, sellerOrderId, cancellationToken);
        if (receipt.Status != HubReceiptStatus.Received)
            throw new InvalidOperationException("Quality check is allowed only after receiving the order.");
        if (!request.Passed && string.IsNullOrWhiteSpace(request.Notes))
            throw new ArgumentException("A failure reason is required when the quality check fails.");

        receipt.CheckedAt = DateTime.UtcNow;
        receipt.CheckedByUserId = userId;
        receipt.CheckResult = request.Passed ? "Passed" : "Failed";
        receipt.CheckReason = CleanNotes(request.Notes);
        ChangeStatus(receipt, request.Passed ? HubReceiptStatus.CheckPassed : HubReceiptStatus.CheckFailed, userId, request.Notes);
        AddPhotos(receipt, request.PhotoPaths, "Check");
        await audit.AddAsync(userId, request.Passed ? "HubQualityCheckPassed" : "HubQualityCheckFailed",
            "SellerOrder", sellerOrderId.ToString(), request.Notes, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await NotifyPartiesSafelyAsync(sellerOrderId,
            request.Passed ? "Hub quality check passed" : "Hub quality check failed",
            request.Passed ? $"Order #{sellerOrderId} passed hub inspection." : $"Order #{sellerOrderId} failed hub inspection. The administrator will review the exception.",
            cancellationToken);
        if (!request.Passed)
            await NotifyAdministratorsSafelyAsync("Hub quality check exception", $"Order #{sellerOrderId} failed hub inspection and needs an admin decision.", cancellationToken);
    }

    public async Task PackAsync(Guid userId, int sellerOrderId, PackHubOrderDto request, CancellationToken cancellationToken = default)
    {
        var receipt = await GetReceiptForStaffAsync(userId, sellerOrderId, cancellationToken);
        if (receipt.Status != HubReceiptStatus.CheckPassed)
            throw new InvalidOperationException("Only orders that passed quality check can be packed.");
        receipt.PackedAt = DateTime.UtcNow;
        AddPhotos(receipt, request.PhotoPaths, "Pack");
        ChangeStatus(receipt, HubReceiptStatus.Packed, userId, "Order packed.");
        receipt.ReadyForDispatchAt = DateTime.UtcNow;
        ChangeStatus(receipt, HubReceiptStatus.ReadyForDispatch, userId, "Ready for dispatch.");
        await audit.AddAsync(userId, "HubOrderReadyForDispatch", "SellerOrder", sellerOrderId.ToString(), null, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await NotifyPartiesSafelyAsync(sellerOrderId, "Order ready for dispatch",
            $"Order #{sellerOrderId} has passed inspection, been packed, and is ready for dispatch.", cancellationToken);
    }

    public async Task DispatchAsync(Guid userId, int sellerOrderId, CancellationToken cancellationToken = default)
    {
        var receipt = await GetReceiptForStaffAsync(userId, sellerOrderId, cancellationToken);
        if (receipt.Status != HubReceiptStatus.ReadyForDispatch)
            throw new InvalidOperationException("Only orders marked ReadyForDispatch can be dispatched.");
        receipt.DispatchedAt = DateTime.UtcNow;
        ChangeStatus(receipt, HubReceiptStatus.Dispatched, userId, "Handed over from the hub to the delivery operation.");
        // Do not set SellerOrderStatus.Shipped here. SRS assigns that transition to Shipment PickedUp.
        await audit.AddAsync(userId, "HubOrderDispatched", "SellerOrder", sellerOrderId.ToString(), null, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await NotifyPartiesSafelyAsync(sellerOrderId, "Order dispatched from hub",
            $"Order #{sellerOrderId} has been handed over from the hub to the delivery operation.", cancellationToken);
    }

    private async Task<int> GetStaffHubIdAsync(Guid userId, CancellationToken ct)
    {
        var hubId = await db.HubStaff.AsNoTracking()
            .Where(staff => staff.UserId == userId && staff.IsActive && staff.Hub.IsActive)
            .Select(staff => (int?)staff.HubId).SingleOrDefaultAsync(ct);
        return hubId ?? throw new UnauthorizedAccessException("No active hub assignment was found for this account.");
    }

    private async Task<HubReceipt> GetReceiptForStaffAsync(Guid userId, int sellerOrderId, CancellationToken ct)
    {
        var hubId = await GetStaffHubIdAsync(userId, ct);
        return await db.HubReceipts.Include(receipt => receipt.StatusHistory).Include(receipt => receipt.SellerOrder)
            .SingleOrDefaultAsync(receipt => receipt.SellerOrderId == sellerOrderId && receipt.HubId == hubId, ct)
            ?? throw new KeyNotFoundException("The hub receipt was not found.");
    }

    private static void ChangeStatus(HubReceipt receipt, HubReceiptStatus next, Guid userId, string? reason)
    {
        HubReceiptWorkflowRules.EnsureTransition(receipt.Status, next);
        var previous = receipt.Status;
        receipt.Status = next;
        receipt.StatusHistory.Add(new HubReceiptStatusHistory
        {
            FromStatus = previous,
            ToStatus = next,
            ChangedByUserId = userId,
            Reason = CleanNotes(reason),
            At = DateTime.UtcNow
        });
    }

    private static void AddPhotos(HubReceipt receipt, IEnumerable<string>? paths, string purpose)
    {
        if (paths is null) return;
        if (purpose is not ("Check" or "Pack")) throw new ArgumentException("Invalid hub photo purpose.");
        var suppliedPaths = paths.Where(path => !string.IsNullOrWhiteSpace(path)).ToList();
        if (suppliedPaths.Count > 10) throw new ArgumentException("A maximum of 10 photos can be attached to one hub operation.");
        foreach (var raw in suppliedPaths)
        {
            var path = raw.Trim();
            if (path.Length > 100 || path.Any(char.IsControl) || !string.Equals(Path.GetFileName(path), path, StringComparison.Ordinal))
                throw new ArgumentException("Invalid private hub photo key.");
            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                throw new ArgumentException("Only JPG, PNG and WebP hub photos are supported.");
            receipt.Photos.Add(new HubReceiptPhoto { Path = path, Purpose = purpose });
        }
    }

    private async Task NotifyPartiesSafelyAsync(int sellerOrderId, string title, string message, CancellationToken ct)
    {
        try
        {
            var parties = await db.SellerOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(order => order.Id == sellerOrderId)
                .Select(order => new { order.Storefront.SellerUserId, order.ParentOrder.CustomerId })
                .SingleAsync(ct);
            var recipients = new[] { parties.SellerUserId, parties.CustomerId }.Where(id => id != Guid.Empty).Distinct();
            foreach (var recipient in recipients)
                await notifications.CreateAsync(recipient, title, message, "Hub", $"/orders/{sellerOrderId}", ct);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Hub notification failed for seller order {SellerOrderId}.", sellerOrderId);
        }
    }

    private async Task NotifyAdministratorsSafelyAsync(string title, string message, CancellationToken ct)
    {
        try
        {
            var adminIds = await (from userRole in db.UserRoles
                                  join role in db.Roles on userRole.RoleId equals role.Id
                                  where role.Name == "Admin" || role.Name == "Administrator"
                                  select userRole.UserId).Distinct().ToListAsync(ct);
            foreach (var adminId in adminIds)
                await notifications.CreateAsync(adminId, title, message, "HubException", "/admin/hubs/exceptions", ct);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not notify administrators about a hub exception.");
        }
    }

    private static string? CleanNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes)) return null;
        var value = notes.Trim();
        return value[..Math.Min(value.Length, 500)];
    }
}