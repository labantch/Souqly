
using Souqly.Domain.Enums;
using System;
using System.Threading.Tasks;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface ISellerOrderService
    {
        Task AcceptOrderAsync(int sellerOrderId, Guid sellerId);

        Task UpdateStatusAsync(
            int sellerOrderId,
            Guid sellerId,
            SellerOrderStatus newStatus,
            string? reason = null);

        Task UpdateFulfillmentInfoAsync(
            int sellerOrderId,
            Guid sellerId,
            string? sellerCourierName,
            string? sellerTrackingRef);
    }
}
