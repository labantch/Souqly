
using Souqly.Business.DTOs.Orders;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface ICustomRequestService
    {
        Task<int> SubmitRequestAsync(
            Guid customerId,
            int storefrontId,
            int? productId,
            string description,
            int quantity,
            DateTime? wantedByDate,
            IEnumerable<string> imagePaths);

        Task<int> SubmitRequestAsync(Guid customerId, CustomRequestDto dto);

        Task SendQuoteAsync(
            int customRequestId,
            Guid sellerId,
            decimal quotePrice,
            int quotePrepDays);

        Task DeclineRequestAsync(
            int customRequestId,
            Guid sellerId,
            string declineReason);

        Task AcceptQuoteAsync(
            int customRequestId,
            Guid customerId);

        Task RejectQuoteAsync(
            int customRequestId,
            Guid customerId);

        Task WithdrawRequestAsync(int customRequestId, Guid customerId);

        Task<int> ConvertToOrderAsync(
            int customRequestId,
            Guid customerId,
            Guid idempotencyKey,
            int hubId,
            decimal deliveryFee,
            decimal commissionRate);

        Task<int> ExpireOverdueRequestsAsync();
        Task<CustomRequestDto?> GetByIdAsync(int customRequestId, Guid userId);
        Task<IReadOnlyList<CustomRequestDto>> GetCustomerRequestsAsync(Guid customerId);
        Task<IReadOnlyList<CustomRequestDto>> GetSellerRequestsAsync(Guid sellerId);
    }
}
