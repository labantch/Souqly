using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IEarningsService
{
    Task<SellerEarningDto> CreateSellerEarningAsync(int storefrontId, int sellerOrderId, int orderItemId,
        decimal grossAmount, decimal commissionRate, decimal commissionAmount, decimal netAmount);
    Task<IReadOnlyList<SellerEarningDto>> GetSellerEarningsByStorefrontAsync(int storefrontId);
    Task<IReadOnlyList<SellerEarningDto>> GetAvailableEarningsByStorefrontAsync(int storefrontId);
    Task<IReadOnlyList<SellerEarningDto>> GetPendingEarningsByStorefrontAsync(int storefrontId);
    Task<IReadOnlyList<SellerEarningDto>> GetAllSellerEarningsAsync();
    Task AdjustEarningAsync(int sellerEarningId, decimal amount, string? reason, Guid? adminUserId);
    Task<decimal> GetAvailableBalanceAsync(int storefrontId);
}
