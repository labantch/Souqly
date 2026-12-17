using Souqly.Domain.Enums;
using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.Domain.Entities.Fulfillment;

public class EarningAdjustment
{
    public int Id { get; set; }
    public int SellerEarningId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public Guid? AdminUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public SellerEarning SellerEarning { get; set; } = null!;
}