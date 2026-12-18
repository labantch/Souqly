using Souqly.Business.Services.Identity;
using Souqly.Domain.Constants;
using Souqly.Domain.Enums;
using Xunit;

namespace Souqly.Tests.Services;

public class IdentityRulesTests
{
    [Fact]
    public void There_are_five_roles() => Assert.Equal(5, AppRoles.All.Distinct().Count());

    [Fact]
    public void New_or_rejected_applicant_can_apply()
    {
        IdentityRules.EnsureCanApply(false, null);
        IdentityRules.EnsureCanApply(false, SellerApplicationStatus.Rejected);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, SellerApplicationStatus.Pending)]
    [InlineData(false, SellerApplicationStatus.Approved)]
    public void Duplicate_application_is_blocked(bool seller, SellerApplicationStatus? latest) =>
        Assert.Throws<IdentityRuleException>(() => IdentityRules.EnsureCanApply(seller, latest));

    [Fact]
    public void Pending_application_can_be_approved_or_rejected_with_reason()
    {
        Assert.Equal(SellerApplicationStatus.Approved, IdentityRules.Decide(SellerApplicationStatus.Pending, true, null));
        Assert.Equal(SellerApplicationStatus.Rejected, IdentityRules.Decide(SellerApplicationStatus.Pending, false, "Incomplete"));
    }

    [Theory]
    [InlineData(SellerApplicationStatus.Pending, false, " ")]
    [InlineData(SellerApplicationStatus.Approved, true, null)]
    [InlineData(SellerApplicationStatus.Rejected, true, null)]
    public void Invalid_decision_is_blocked(SellerApplicationStatus current, bool approve, string? reason) =>
        Assert.Throws<IdentityRuleException>(() => IdentityRules.Decide(current, approve, reason));

    [Fact]
    public void Admin_cannot_suspend_self_or_suspend_without_reason()
    {
        var admin = Guid.NewGuid();
        Assert.Throws<IdentityRuleException>(() => IdentityRules.EnsureCanChangeSuspension(admin, admin, true, "x"));
        Assert.Throws<IdentityRuleException>(() => IdentityRules.EnsureCanChangeSuspension(admin, Guid.NewGuid(), true, null));
        IdentityRules.EnsureCanChangeSuspension(admin, Guid.NewGuid(), false, null);
    }

    [Theory]
    [InlineData(AppRoles.HubStaff, null)]
    [InlineData(AppRoles.Administrator, 1)]
    public void Invalid_staff_is_blocked(string role, int? hub) =>
        Assert.Throws<IdentityRuleException>(() => IdentityRules.EnsureValidStaff(role, hub));

    [Fact]
    public void Coverage_is_distinct_valid_and_not_empty()
    {
        var valid = new HashSet<int> { 1, 2, 3 };
        Assert.Equal(new[] { 1, 2 }, IdentityRules.NormalizeCoverage([2, 1, 2], valid));
        Assert.Throws<IdentityRuleException>(() => IdentityRules.NormalizeCoverage([], valid));
        Assert.Throws<IdentityRuleException>(() => IdentityRules.NormalizeCoverage([99], valid));
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void Default_address_rule(bool requested, bool hasOther, bool expected) =>
        Assert.Equal(expected, IdentityRules.ShouldBeDefault(requested, hasOther));
}
