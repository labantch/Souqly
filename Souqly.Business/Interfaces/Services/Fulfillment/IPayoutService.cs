using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IPayoutService
{
    Task<PayoutDto> CreatePayoutAsync(CreatePayoutDto dto);
    Task<PayoutDto?> GetPayoutByIdAsync(int payoutId);
    Task<IReadOnlyList<PayoutDto>> GetPayoutsByStorefrontAsync(int storefrontId);
    Task<IReadOnlyList<PayoutDto>> GetAllPayoutsAsync();
    Task<PayoutDto> ReviewPayoutAsync(ReviewPayoutDto dto);
    Task<PayoutDto> ProcessPayoutAsync(ProcessPayoutDto dto);
    Task<decimal> GetAvailableBalanceAsync(int storefrontId);
    Task<IReadOnlyList<PayoutItemDto>> GetPayoutItemsAsync(int payoutId);
}
