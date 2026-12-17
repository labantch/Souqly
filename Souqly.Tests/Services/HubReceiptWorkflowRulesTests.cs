using Xunit;
using Souqly.Business.Services.Hubs;
using Souqly.Domain.Enums;

namespace Souqly.Tests;

public class HubReceiptWorkflowRulesTests
{
    [Theory]
    [InlineData(HubReceiptStatus.Expected, HubReceiptStatus.Received)]
    [InlineData(HubReceiptStatus.Received, HubReceiptStatus.CheckPassed)]
    [InlineData(HubReceiptStatus.Received, HubReceiptStatus.CheckFailed)]
    [InlineData(HubReceiptStatus.CheckFailed, HubReceiptStatus.Expected)]
    [InlineData(HubReceiptStatus.CheckPassed, HubReceiptStatus.Packed)]
    [InlineData(HubReceiptStatus.Packed, HubReceiptStatus.ReadyForDispatch)]
    [InlineData(HubReceiptStatus.ReadyForDispatch, HubReceiptStatus.Dispatched)]
    public void Allows_documented_workflow_steps(HubReceiptStatus current, HubReceiptStatus next) =>
        Assert.True(HubReceiptWorkflowRules.CanTransition(current, next));

    [Theory]
    [InlineData(HubReceiptStatus.Expected, HubReceiptStatus.CheckPassed)]
    [InlineData(HubReceiptStatus.Received, HubReceiptStatus.Packed)]
    [InlineData(HubReceiptStatus.CheckFailed, HubReceiptStatus.Packed)]
    [InlineData(HubReceiptStatus.Dispatched, HubReceiptStatus.Received)]
    public void Rejects_invalid_workflow_jumps(HubReceiptStatus current, HubReceiptStatus next)
    {
        Assert.False(HubReceiptWorkflowRules.CanTransition(current, next));
        Assert.Throws<InvalidOperationException>(() => HubReceiptWorkflowRules.EnsureTransition(current, next));
    }
}
