using Souqly.Domain.Constants;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Identity;

/// <summary>A business rule violation; the message is "English|Arabic".</summary>
public sealed class IdentityRuleException(string message) : InvalidOperationException(message);

public static class IdentityRules
{
    public static void EnsureCanApply(bool isAlreadySeller, SellerApplicationStatus? latest)
    {
        if (isAlreadySeller || latest == SellerApplicationStatus.Approved)
            throw new IdentityRuleException("You are already an approved seller.|أنت بائع معتمد بالفعل.");
        if (latest == SellerApplicationStatus.Pending)
            throw new IdentityRuleException("Your application is already under review.|طلبك قيد المراجعة بالفعل.");
    }

    public static SellerApplicationStatus Decide(SellerApplicationStatus current, bool approve, string? reason)
    {
        if (current != SellerApplicationStatus.Pending)
            throw new IdentityRuleException("This application was already reviewed.|تمت مراجعة هذا الطلب من قبل.");
        if (!approve && string.IsNullOrWhiteSpace(reason))
            throw new IdentityRuleException("A rejection reason is required.|سبب الرفض مطلوب.");
        return approve ? SellerApplicationStatus.Approved : SellerApplicationStatus.Rejected;
    }

    public static void EnsureCanChangeSuspension(Guid adminId, Guid targetId, bool suspend, string? reason)
    {
        if (adminId == targetId)
            throw new IdentityRuleException("You cannot suspend your own account.|لا يمكنك إيقاف حسابك.");
        if (suspend && string.IsNullOrWhiteSpace(reason))
            throw new IdentityRuleException("A suspension reason is required.|سبب الإيقاف مطلوب.");
    }

    public static void EnsureValidStaff(string role, int? hubId)
    {
        if (role is not (AppRoles.HubStaff or AppRoles.DeliveryProvider))
            throw new IdentityRuleException("Choose Hub Staff or Delivery Provider.|اختر موظف مركز أو مندوب توصيل.");
        if (role == AppRoles.HubStaff && hubId is null or <= 0)
            throw new IdentityRuleException("Hub staff must be linked to exactly one hub.|يجب ربط موظف المركز بمركز واحد.");
    }

    public static IReadOnlyList<int> NormalizeCoverage(IEnumerable<int> selected, IReadOnlySet<int> validIds)
    {
        var ids = selected.Distinct().Order().ToList();
        if (ids.Count == 0)
            throw new IdentityRuleException("Select at least one governorate.|اختر محافظة واحدة على الأقل.");
        if (ids.Any(id => !validIds.Contains(id)))
            throw new IdentityRuleException("Unknown governorate.|محافظة غير معروفة.");
        return ids;
    }

    /// <summary>The first address is always the default.</summary>
    public static bool ShouldBeDefault(bool requested, bool hasOtherDefault) => requested || !hasOtherDefault;
}
