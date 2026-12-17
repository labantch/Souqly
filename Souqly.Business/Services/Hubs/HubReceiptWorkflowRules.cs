using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Hubs;

public static class HubReceiptWorkflowRules
{
    public static bool CanTransition(HubReceiptStatus current, HubReceiptStatus next) => (current, next) switch
    {
        (HubReceiptStatus.Expected, HubReceiptStatus.Received) => true,
        (HubReceiptStatus.Received, HubReceiptStatus.CheckPassed or HubReceiptStatus.CheckFailed) => true,
        (HubReceiptStatus.CheckFailed, HubReceiptStatus.Expected) => true, // Admin waits for replacement.
        (HubReceiptStatus.CheckPassed, HubReceiptStatus.Packed) => true,
        (HubReceiptStatus.Packed, HubReceiptStatus.ReadyForDispatch) => true,
        (HubReceiptStatus.ReadyForDispatch, HubReceiptStatus.Dispatched) => true,
        _ => false
    };

    public static void EnsureTransition(HubReceiptStatus current, HubReceiptStatus next)
    {
        if (!CanTransition(current, next))
            throw new InvalidOperationException($"Invalid hub receipt transition: {current} -> {next}.");
    }
}
