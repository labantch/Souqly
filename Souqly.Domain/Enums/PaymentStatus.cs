namespace Souqly.Domain.Enums
{
    public enum PaymentStatus
    {
        Pending,
        Processing,
        Paid,
        Failed,
        Cancelled,
        Expired,
        PartiallyRefunded,
        Refunded
    }
}