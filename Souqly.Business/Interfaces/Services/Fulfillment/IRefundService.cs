using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IRefundService
{
    Task<RefundDto> CreateRefundAsync(CreateRefundDto dto);
    Task<RefundDto?> GetRefundByIdAsync(int refundId);
    Task<IReadOnlyList<RefundDto>> GetRefundsByPaymentAsync(int paymentId);
    Task<IReadOnlyList<RefundDto>> GetRefundsBySellerOrderAsync(int sellerOrderId);
    Task<RefundDto> ReviewRefundAsync(ReviewRefundDto dto);
    Task<RefundDto> ProcessRefundAsync(ProcessRefundDto dto);
    Task<IReadOnlyList<RefundDto>> GetAllRefundsAsync();
    Task<decimal> GetRefundableAmountAsync(int paymentId);
}
