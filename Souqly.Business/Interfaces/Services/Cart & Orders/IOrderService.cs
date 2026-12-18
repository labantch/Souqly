using Souqly.Business.DTOs.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Interfaces.Services.Cart___Orders
{
    public interface IOrderService
    {
        Task<int> CreateOrderAsync(
            Guid userId,
            Guid idempotencyKey,
            PaymentMethod paymentMethod,
            int hubId,
            decimal deliveryFee,
            decimal commissionRate,
            decimal depositAmount,
            string contactName = "Customer",
            string contactPhone = "01000000000",
            string shippingAddress = "N/A");

        Task<int> CreateOrderAsync(Guid userId, CreateOrderDto dto);
        Task ConfirmOnlinePaymentAsync(int parentOrderId, Guid userId);
        Task<int> ExpireAwaitingPaymentOrdersAsync();
        Task CustomerCancelPendingSellerOrderAsync(int sellerOrderId, Guid customerId, string? reason = null);
        Task<OrderDto?> GetOrderByIdAsync(int parentOrderId, Guid customerId);
        Task<IReadOnlyList<OrderDto>> GetCustomerOrdersAsync(Guid customerId);
        Task<IReadOnlyList<OrderDto>> GetAllOrdersAsync();
    }
}
