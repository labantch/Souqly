
using Souqly.Business.DTOs.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface ISellerOrderService
    {
        Task AcceptOrderAsync(int sellerOrderId, Guid sellerId);

        Task RejectOrderAsync(int sellerOrderId, Guid sellerId, string? reason = null);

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

        Task<IReadOnlyList<SellerOrderDto>> GetSellerOrdersAsync(Guid sellerId);
        Task<SellerOrderDto?> GetSellerOrderByIdAsync(int sellerOrderId, Guid sellerId);
    }
}
