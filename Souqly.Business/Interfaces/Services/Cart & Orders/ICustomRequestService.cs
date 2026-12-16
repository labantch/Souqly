
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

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
    }
}
