using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.Domain.Entities.Fulfillment;

public class PayoutItem
{
    public int Id { get; set; }
    public int PayoutId { get; set; }
    public int SellerEarningId { get; set; }
    public decimal Amount { get; set; }

    public Payout Payout { get; set; } = null!;
    public SellerEarning SellerEarning { get; set; } = null!;
}