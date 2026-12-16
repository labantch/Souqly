
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;
using System;
using System.Threading.Tasks;

namespace Souqly.Business.Services.Cart___Orders
{
    public class CancellationService : ICancellationService
    {
        private readonly IGenericRepository<CancellationRequest, int> _cancellationRequestRepository;
        private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;

        public CancellationService(
            IGenericRepository<CancellationRequest, int> cancellationRequestRepository,
            IGenericRepository<SellerOrder, int> sellerOrderRepository)
        {
            _cancellationRequestRepository = cancellationRequestRepository;
            _sellerOrderRepository = sellerOrderRepository;
        }

        public async Task RequestCancellationAsync(
            int sellerOrderId,
            Guid customerId,
            string? reason)
        {
            var sellerOrder = await _sellerOrderRepository.GetByIdAsync(sellerOrderId);

            if (sellerOrder == null)
                throw new InvalidOperationException("Seller order not found.");


            if (sellerOrder.Status == SellerOrderStatus.Cancelled ||
                sellerOrder.Status == SellerOrderStatus.Completed ||
                sellerOrder.Status == SellerOrderStatus.Shipped)
                throw new InvalidOperationException("This order cannot be cancelled.");

            var cancellationRequest = new CancellationRequest
            {
                SellerOrderId = sellerOrderId,
                RequestedByUserId = customerId,
                Reason = reason,
                Status = CancellationStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _cancellationRequestRepository.Add(cancellationRequest);

            await _cancellationRequestRepository.SaveAsync();
        }

        public async Task ApproveCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string? decisionReason,
            string restockOutcome)
        {
            var cancellationRequest =
                await _cancellationRequestRepository.GetByIdAsync(cancellationRequestId);

            if (cancellationRequest == null)
                throw new InvalidOperationException("Cancellation request not found.");

            if (cancellationRequest.Status != CancellationStatus.Pending)
                throw new InvalidOperationException("This request has already been decided.");

            var sellerOrder =
                await _sellerOrderRepository.GetByIdAsync(cancellationRequest.SellerOrderId);

            if (sellerOrder == null)
                throw new InvalidOperationException("Seller order not found.");

            if (sellerOrder.Status == SellerOrderStatus.Cancelled ||
                sellerOrder.Status == SellerOrderStatus.Completed ||
                sellerOrder.Status == SellerOrderStatus.Shipped)
                throw new InvalidOperationException("This order cannot be cancelled.");

            cancellationRequest.Status = CancellationStatus.Approved;
            cancellationRequest.DecidedByUserId = decidedByUserId;
            cancellationRequest.DecisionReason = decisionReason;
            cancellationRequest.DecidedAt = DateTime.UtcNow;
            cancellationRequest.RestockOutcome = restockOutcome;

            sellerOrder.Status = SellerOrderStatus.Cancelled;

            _cancellationRequestRepository.Update(cancellationRequest);
            _sellerOrderRepository.Update(sellerOrder);

            await _cancellationRequestRepository.SaveAsync();
        }

        public async Task RejectCancellationAsync(
            int cancellationRequestId,
            Guid decidedByUserId,
            string decisionReason)
        {
            var cancellationRequest =
                await _cancellationRequestRepository.GetByIdAsync(cancellationRequestId);

            if (cancellationRequest == null)
                throw new InvalidOperationException("Cancellation request not found.");

            if (cancellationRequest.Status != CancellationStatus.Pending)
                throw new InvalidOperationException("This request has already been decided.");

            if (string.IsNullOrWhiteSpace(decisionReason))
                throw new ArgumentException("A rejection reason is required.");

            cancellationRequest.Status = CancellationStatus.Rejected;
            cancellationRequest.DecidedByUserId = decidedByUserId;
            cancellationRequest.DecisionReason = decisionReason;
            cancellationRequest.DecidedAt = DateTime.UtcNow;

            _cancellationRequestRepository.Update(cancellationRequest);

            await _cancellationRequestRepository.SaveAsync();
        }
    }
}
