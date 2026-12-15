namespace Souqly.Domain.Enums;

public enum HubReceiptStatus
{
    Expected = 0,
    Received = 1,
    CheckPassed = 2,
    CheckFailed = 3,
    Packed = 4,
    ReadyForDispatch = 5,
    Dispatched = 6
}
