
using System;
using System.Threading.Tasks;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface ICancellationService
    {
        Task RequestCancellationAsync(
            int sellerOrderId,
            Guid customerId,
            string? reason);

        Task ApproveCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string? decisionReason,
            string restockOutcome);

        Task RejectCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string decisionReason);
    }
}
