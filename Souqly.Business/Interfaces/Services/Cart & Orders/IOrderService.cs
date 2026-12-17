using Souqly.Business.Interfaces.Repositories;
using Souqly.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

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
                decimal depositAmount);
    }
}
