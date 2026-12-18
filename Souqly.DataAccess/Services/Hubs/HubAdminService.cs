using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Souqly.Business.DTOs.Hubs;
using Souqly.Business.Interfaces.Services.Hubs;
using Souqly.Business.Interfaces.Services.Platform;
using Souqly.Business.Services.Hubs;
using Souqly.DataAccess.Data;
using Souqly.Domain.Entities.Hubs;
using Souqly.Domain.Entities.Platform;
using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Services.Hubs;

public sealed class HubAdminService(
    SouqlyDbContext db,
    IAuditLogService audit,
    INotificationService notifications,
    ILogger<HubAdminService> logger) : IHubAdminService
{
    public async Task<IReadOnlyList<HubExceptionDto>> GetOpenExceptionsAsync(CancellationToken cancellationToken = default)
    {
        var receipts = await db.HubReceipts.AsNoTracking()
            .Include(receipt => receipt.SellerOrder)
            .Include(receipt => receipt.Photos)
            .Where(receipt => receipt.Status == HubReceiptStatus.CheckFailed)
            .OrderBy(receipt => receipt.CheckedAt ?? DateTime.MinValue)
            .ThenByDescending(receipt => receipt.CreatedAt)
            .ToListAsync(cancellationToken);

        return receipts.Select(receipt => new HubExceptionDto(
            receipt.Id,
            receipt.SellerOrderId,
            receipt.SellerOrder?.Reference ?? string.Empty,
            receipt.HubId,
            receipt.Status,
            receipt.CheckReason,
            receipt.CheckedAt,
            receipt.CreatedAt,
            receipt.AdminDecision,
            receipt.ReplacementDeadline,
            receipt.Photos.Select(photo => $"/admin/hubs/photos/{photo.Id}").ToArray())).ToList();
    }

    public async Task<HubPhotoDto?> GetPhotoAsync(int photoId, CancellationToken cancellationToken = default) =>
        await db.HubReceiptPhotos.AsNoTracking()
            .Where(photo => photo.Id == photoId)
            .Select(photo => new HubPhotoDto(photo.Path, photo.Purpose))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task ResolveExceptionAsync(Guid adminUserId, ResolveHubExceptionDto request, CancellationToken cancellationToken = default)
    {
        if (adminUserId == Guid.Empty) throw new ArgumentException("A valid administrator is required.");
        if (string.IsNullOrWhiteSpace(request.ResolutionNotes)) throw new ArgumentException("Resolution notes are required.");
        if (request.Decision is not (HubExceptionDecision.Wait or HubExceptionDecision.Cancel))
            throw new ArgumentException("Choose Wait or Cancel.");

        var receipt = await db.HubReceipts.Include(item => item.StatusHistory).Include(item => item.SellerOrder)
            .SingleOrDefaultAsync(item => item.Id == request.ReceiptId, cancellationToken)
            ?? throw new KeyNotFoundException("Hub exception not found.");
        if (receipt.Status != HubReceiptStatus.CheckFailed || receipt.AdminDecision != HubExceptionDecision.None)
            throw new InvalidOperationException("This hub exception has already been resolved.");

        var now = DateTime.UtcNow;
        receipt.AdminDecision = request.Decision;
        receipt.DecidedByAdminId = adminUserId;
        receipt.DecidedAt = now;
        receipt.DecisionReason = request.ResolutionNotes.Trim()[..Math.Min(request.ResolutionNotes.Trim().Length, 500)];

        if (request.Decision == HubExceptionDecision.Wait)
        {
            var days = await GetPositiveSettingAsync("Hub.ReplacementWaitDays", 3, cancellationToken);
            receipt.ReplacementDeadline = now.AddDays(days);
            receipt.CheckResult = null;
            receipt.CheckedAt = null;
            receipt.CheckedByUserId = null;
            HubReceiptWorkflowRules.EnsureTransition(receipt.Status, HubReceiptStatus.Expected);
            var previous = receipt.Status;
            receipt.Status = HubReceiptStatus.Expected;
            receipt.StatusHistory.Add(new HubReceiptStatusHistory
            {
                FromStatus = previous, ToStatus = HubReceiptStatus.Expected, ChangedByUserId = adminUserId,
                Reason = receipt.DecisionReason, At = now
            });
        }
        else
        {
            receipt.SellerOrder.Status = SellerOrderStatus.Cancelled;
            await QueueFullRefundAsync(receipt.SellerOrderId, receipt.Id, adminUserId, receipt.DecisionReason, now, cancellationToken);
            await RecalculateParentOrderStatusAsync(receipt.SellerOrder.ParentOrderId, cancellationToken);
        }

        await audit.AddAsync(adminUserId,
            request.Decision == HubExceptionDecision.Wait ? "HubReplacementRequested" : "HubExceptionCancelledFullRefundRequested",
            "HubReceipt", receipt.Id.ToString(), receipt.DecisionReason, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await NotifyOrderPartiesSafelyAsync(receipt.SellerOrderId,
            request.Decision == HubExceptionDecision.Wait ? "Replacement requested" : "Order cancelled after hub inspection",
            request.Decision == HubExceptionDecision.Wait
                ? $"A replacement is required for order #{receipt.SellerOrderId}. Deadline: {receipt.ReplacementDeadline:yyyy-MM-dd}."
                : $"Order #{receipt.SellerOrderId} was cancelled after a failed hub inspection. A full refund request has been queued.",
            cancellationToken);
        await NotifyAdministratorsSafelyAsync("Hub exception decision recorded", $"Admin decision for order #{receipt.SellerOrderId}: {request.Decision}.", cancellationToken);
    }

    public async Task ProcessExpiredReplacementsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var expired = await db.HubReceipts.Include(receipt => receipt.SellerOrder)
            .Where(receipt => receipt.AdminDecision == HubExceptionDecision.Wait &&
                receipt.Status == HubReceiptStatus.Expected && receipt.ReplacementDeadline <= now &&
                receipt.SellerOrder.Status != SellerOrderStatus.Cancelled)
            .ToListAsync(cancellationToken);

        foreach (var receipt in expired)
        {
            receipt.AdminDecision = HubExceptionDecision.Cancel;
            receipt.DecidedByAdminId = null;
            receipt.DecidedAt = now;
            receipt.DecisionReason = "Replacement deadline expired; automatic cancellation under the hub exception policy.";
            receipt.SellerOrder.Status = SellerOrderStatus.Cancelled;
            await QueueFullRefundAsync(receipt.SellerOrderId, receipt.Id, null, receipt.DecisionReason, now, cancellationToken);
            await RecalculateParentOrderStatusAsync(receipt.SellerOrder.ParentOrderId, cancellationToken);
            await audit.AddAsync(null, "HubReplacementExpiredFullRefundRequested", "HubReceipt",
                receipt.Id.ToString(), receipt.DecisionReason, cancellationToken: cancellationToken);
        }

        if (expired.Count > 0) await db.SaveChangesAsync(cancellationToken);
        foreach (var receipt in expired)
        {
            await NotifyOrderPartiesSafelyAsync(receipt.SellerOrderId, "Replacement deadline expired",
                $"Order #{receipt.SellerOrderId} was cancelled because the replacement deadline expired. A full refund request has been queued.", cancellationToken);
            await NotifyAdministratorsSafelyAsync("Hub replacement expired", $"Order #{receipt.SellerOrderId} was automatically cancelled after the replacement deadline.", cancellationToken);
        }
    }

    public async Task ProcessLateSellerOrdersAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var graceDays = await GetPositiveSettingAsync("Hub.LateGraceDays", 3, cancellationToken);
        var candidates = await db.SellerOrders.Include(order => order.Storefront).Include(order => order.ParentOrder)
            .Where(order => order.Status == SellerOrderStatus.Processing && order.HandInDate != null && order.HandInDate <= now)
            .ToListAsync(cancellationToken);

        var newlyLate = new List<int>();
        var cancelled = new List<int>();
        foreach (var order in candidates)
        {
            if (order.LateFlaggedAt is null)
            {
                order.LateFlaggedAt = now;
                newlyLate.Add(order.Id);
                await audit.AddAsync(null, "SellerOrderFlaggedLate", "SellerOrder", order.Id.ToString(),
                    "The seller did not mark the order InboundToHub by the hand-in date.", cancellationToken: cancellationToken);
                continue;
            }

            if (order.HandInDate!.Value.AddDays(graceDays) <= now)
            {
                order.Status = SellerOrderStatus.Cancelled;
                cancelled.Add(order.Id);
                var hasRefundRequest = await db.HubExceptionRefundRequests.AnyAsync(
                    refund => refund.SellerOrderId == order.Id, cancellationToken);
                if (!hasRefundRequest)
                    await QueueFullRefundAsync(order.Id, null, null,
                        "Seller missed the hand-in date and the late grace period expired.", now, cancellationToken);
                await RecalculateParentOrderStatusAsync(order.ParentOrderId, cancellationToken);
                await audit.AddAsync(null, "LateSellerOrderCancelledFullRefundRequested", "SellerOrder", order.Id.ToString(),
                    "Late grace period expired; full refund request queued for the Payments module.", cancellationToken: cancellationToken);
            }
        }

        if (newlyLate.Count > 0 || cancelled.Count > 0)
            await db.SaveChangesAsync(cancellationToken);

        foreach (var id in newlyLate)
            await NotifyOrderPartiesSafelyAsync(id, "Seller order is late",
                $"Order #{id} has passed its hand-in date. The seller has a {graceDays}-day grace period.", cancellationToken);
        foreach (var id in cancelled)
            await NotifyOrderPartiesSafelyAsync(id, "Late seller order cancelled",
                $"Order #{id} was cancelled after the late grace period. A full refund request has been queued.", cancellationToken);
        if (newlyLate.Count > 0 || cancelled.Count > 0)
            await NotifyAdministratorsSafelyAsync("Late seller order update",
                $"{newlyLate.Count} order(s) were flagged late and {cancelled.Count} order(s) were cancelled after the grace period.", cancellationToken);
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
                await notifications.CreateAsync(adminId, title, message, "HubOperations", "/admin/hubs/exceptions", ct);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not notify administrators about hub operations.");
        }
    }

    private async Task QueueFullRefundAsync(int sellerOrderId, int? receiptId, Guid? adminUserId, string reason, DateTime now, CancellationToken ct)
    {
        var alreadyQueued = await db.HubExceptionRefundRequests.AnyAsync(
            request => request.SellerOrderId == sellerOrderId, ct);
        if (alreadyQueued) return;
        db.HubExceptionRefundRequests.Add(new HubExceptionRefundRequest
        {
            SellerOrderId = sellerOrderId,
            HubReceiptId = receiptId,
            RequestedByAdminId = adminUserId,
            RefundPolicy = "Full",
            Reason = reason,
            Status = "Pending",
            CreatedAt = now
        });
    }

    private async Task RecalculateParentOrderStatusAsync(int parentOrderId, CancellationToken ct)
    {
        var parent = await db.ParentOrders.Include(order => order.SellerOrders)
            .SingleOrDefaultAsync(order => order.Id == parentOrderId, ct);
        if (parent is null || parent.SellerOrders.Count == 0) return;
        var statuses = parent.SellerOrders.Select(order => order.Status).ToArray();
        if (statuses.All(status => status == SellerOrderStatus.Cancelled))
            parent.Status = ParentOrderStatus.Cancelled;
        else if (statuses.All(status => status == SellerOrderStatus.Completed))
            parent.Status = ParentOrderStatus.Completed;
        else if (statuses.Any(status => status == SellerOrderStatus.Completed))
            parent.Status = ParentOrderStatus.PartiallyCompleted;
        else
            parent.Status = ParentOrderStatus.Open;
    }

    private async Task<int> GetPositiveSettingAsync(string key, int fallback, CancellationToken ct)
    {
        var value = await db.SystemSettings.AsNoTracking().Where(setting => setting.Key == key)
            .Select(setting => setting.Value).SingleOrDefaultAsync(ct);
        return int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
    }

    private async Task NotifyOrderPartiesSafelyAsync(int sellerOrderId, string title, string message, CancellationToken ct)
    {
        try
        {
            var parties = await db.SellerOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(order => order.Id == sellerOrderId)
                .Select(order => new { order.Storefront.SellerUserId, order.ParentOrder.CustomerId })
                .SingleAsync(ct);
            foreach (var userId in new[] { parties.SellerUserId, parties.CustomerId }.Where(id => id != Guid.Empty).Distinct())
                await notifications.CreateAsync(userId, title, message, "HubException", $"/orders/{sellerOrderId}", ct);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not notify parties about hub exception for order {SellerOrderId}.", sellerOrderId);
        }
    }
}
