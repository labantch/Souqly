
using Souqly.Business.DTOs.Orders;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface ICancellationService
    {
        Task RequestCancellationAsync(
            int sellerOrderId,
            Guid customerId,
            string? reason);

        Task RequestCancellationAsync(Guid customerId, CancellationRequestDto dto);

        Task ApproveCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string? decisionReason,
            string restockOutcome);

        Task RejectCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string decisionReason);

        Task WithdrawCancellationAsync(int cancellationRequestId, Guid customerId);
        Task EscalateCancellationAsync(int cancellationRequestId, Guid customerId);
        Task<int> EscalateTimedOutRequestsAsync(int timeoutHours = 48);
        Task<IReadOnlyList<CancellationRequestDto>> GetSellerCancellationRequestsAsync(Guid sellerId);
        Task<IReadOnlyList<CancellationRequestDto>> GetCustomerCancellationRequestsAsync(Guid customerId);
        Task<IReadOnlyList<CancellationRequestDto>> GetEscalatedCancellationRequestsAsync();
    }
}
