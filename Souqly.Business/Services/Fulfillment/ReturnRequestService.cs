using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class ReturnRequestService : IReturnRequestService
{
    private readonly IGenericRepository<ReturnRequest, int> _returnRequestRepository;
    private readonly IGenericRepository<ReturnPhoto, int> _returnPhotoRepository;
    private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
    private readonly IGenericRepository<Shipment, int> _shipmentRepository;
    private readonly IGenericRepository<Refund, int> _refundRepository;
    private readonly IGenericRepository<Payment, int> _paymentRepository;
    private readonly IOrderRepository _orderRepository;

    public ReturnRequestService(
        IGenericRepository<ReturnRequest, int> returnRequestRepository,
        IGenericRepository<ReturnPhoto, int> returnPhotoRepository,
        IGenericRepository<SellerOrder, int> sellerOrderRepository,
        IGenericRepository<Shipment, int> shipmentRepository,
        IGenericRepository<Refund, int> refundRepository,
        IGenericRepository<Payment, int> paymentRepository,
        IOrderRepository orderRepository)
    {
        _returnRequestRepository = returnRequestRepository;
        _returnPhotoRepository = returnPhotoRepository;
        _sellerOrderRepository = sellerOrderRepository;
        _shipmentRepository = shipmentRepository;
        _refundRepository = refundRepository;
        _paymentRepository = paymentRepository;
        _orderRepository = orderRepository;
    }

    public async Task<ReturnRequestDto> CreateReturnRequestAsync(CreateReturnRequestDto dto)
    {
        if (dto.SellerOrderId <= 0)
            throw new ArgumentException("Invalid seller order.", nameof(dto.SellerOrderId));
        if (dto.OrderItemId <= 0)
            throw new ArgumentException("Invalid order item.", nameof(dto.OrderItemId));
        if (dto.ShipmentId <= 0)
            throw new ArgumentException("Invalid shipment.", nameof(dto.ShipmentId));
        if (dto.UserId == Guid.Empty)
            throw new ArgumentException("Invalid user.", nameof(dto.UserId));

        var sellerOrder = await _sellerOrderRepository.GetByIdAsync(dto.SellerOrderId);
        if (sellerOrder == null)
            throw new KeyNotFoundException("Seller order not found.");

        var shipment = await _shipmentRepository.GetByIdAsync(dto.ShipmentId);
        if (shipment == null)
            throw new KeyNotFoundException("Shipment not found.");
        if (shipment.SellerOrderId != dto.SellerOrderId)
            throw new InvalidOperationException("Shipment does not belong to the specified seller order.");

        var now = DateTime.UtcNow;
        var returnRequest = new ReturnRequest
        {
            SellerOrderId = dto.SellerOrderId,
            OrderItemId = dto.OrderItemId,
            UserId = dto.UserId,
            ShipmentId = dto.ShipmentId,
            Reason = dto.Reason,
            Description = dto.Description,
            Status = ReturnRequestStatus.Submitted,
            RequestedAt = now,
        };

        _returnRequestRepository.Add(returnRequest);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(returnRequest);
    }

    public async Task<ReturnPhotoDto> UploadReturnPhotoAsync(int returnRequestId, Guid userId, string fileUrl, string? caption)
    {
        if (returnRequestId <= 0)
            throw new ArgumentException("Invalid return request.", nameof(returnRequestId));
        if (userId == Guid.Empty)
            throw new ArgumentException("Invalid user.", nameof(userId));
        if (string.IsNullOrWhiteSpace(fileUrl))
            throw new ArgumentException("File URL is required.", nameof(fileUrl));

        var rr = await _returnRequestRepository.GetByIdAsync(returnRequestId);
        if (rr == null)
            throw new KeyNotFoundException("Return request not found.");
        if (rr.UserId != userId)
            throw new UnauthorizedAccessException("You are not the owner of this return request.");

        var now = DateTime.UtcNow;

        var photo = new ReturnPhoto
        {
            ReturnRequestId = returnRequestId,
            Url = fileUrl,
            Stage = ReturnPhotoStage.Submission,
            Caption = caption,
            CreatedAt = now
        };

        _returnPhotoRepository.Add(photo);
        await _orderRepository.SaveChangesAsync();

        return new ReturnPhotoDto
        {
            Id = photo.Id,
            ReturnRequestId = photo.ReturnRequestId,
            Url = photo.Url,
            Caption = photo.Caption,
            CreatedAt = photo.CreatedAt
        };
    }

    public async Task<ReturnRequestDto?> GetReturnRequestByIdAsync(int returnRequestId)
    {
        if (returnRequestId <= 0) return null;
        var rr = await _returnRequestRepository.GetByIdAsync(returnRequestId);
        return rr == null ? null : MapToDto(rr);
    }

    public async Task<IReadOnlyList<ReturnRequestDto>> GetReturnRequestsByUserAsync(Guid userId)
    {
        if (userId == Guid.Empty) return Array.Empty<ReturnRequestDto>();
        var requests = await _returnRequestRepository.GetAllAsync();
        return requests.Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RequestedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<ReturnRequestDto>> GetReturnRequestsBySellerOrderAsync(int sellerOrderId)
    {
        var requests = await _returnRequestRepository.GetAllAsync();
        return requests.Where(r => r.SellerOrderId == sellerOrderId)
            .OrderByDescending(r => r.RequestedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<ReturnRequestDto> ReviewReturnRequestAsync(ReviewReturnRequestDto dto)
    {
        if (dto.ReturnRequestId <= 0)
            throw new ArgumentException("Invalid return request.", nameof(dto.ReturnRequestId));
        if (dto.ReviewedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid reviewer.", nameof(dto.ReviewedByUserId));

        var rr = await _returnRequestRepository.GetByIdAsync(dto.ReturnRequestId);
        if (rr == null)
            throw new KeyNotFoundException("Return request not found.");

        if (rr.Status != ReturnRequestStatus.Submitted && rr.Status != ReturnRequestStatus.UnderReview)
            throw new InvalidOperationException("Only submitted or under review return requests can be reviewed.");

        var now = DateTime.UtcNow;
        rr.Status = dto.Status;
        rr.ReviewedByUserId = dto.ReviewedByUserId;
        rr.ReviewedAt = now;
        rr.RejectionReason = dto.RejectionReason;
        rr.ReturnShipmentId = dto.ReturnShipmentId;
        rr.RefundAmount = dto.RefundAmount;

        if (dto.Status == ReturnRequestStatus.Approved)
        {
            rr.Status = ReturnRequestStatus.Approved;

            // When an approved return requires a refund, create the Refund record linked to the order's payment.
            if (rr.RefundAmount > 0)
            {
                var sellerOrder = await _sellerOrderRepository.GetByIdAsync(rr.SellerOrderId);
                if (sellerOrder != null)
                {
                    var parentOrder = await _orderRepository.GetParentOrderWithDetailsAsync(sellerOrder.ParentOrderId);
                    var payment = parentOrder != null
                        ? (await _paymentRepository.GetAllAsync()).FirstOrDefault(p => p.ParentOrderId == parentOrder.Id && p.Status == PaymentStatus.Paid)
                        : null;

                    if (payment != null)
                    {
                        var existingRefunds = await _refundRepository.GetAllAsync();
                        var alreadyRefunded = existingRefunds.Any(r =>
                            r.PaymentId == payment.Id &&
                            r.Status != RefundStatus.Rejected &&
                            r.Status != RefundStatus.Failed);

                        if (!alreadyRefunded)
                        {
                            var refundable = payment.Amount - payment.RefundedAmount;
                            if (rr.RefundAmount <= refundable)
                            {
                                var refund = new Refund
                                {
                                    PaymentId = payment.Id,
                                    SellerOrderId = rr.SellerOrderId,
                                    Amount = rr.RefundAmount,
                                    Reason = $"Return request #{rr.Id} approved",
                                    Status = RefundStatus.Requested,
                                    RequestedByUserId = rr.UserId,
                                    CreatedAt = now
                                };
                                _refundRepository.Add(refund);
                            }
                        }
                    }
                }
            }
        }

        _returnRequestRepository.Update(rr);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(rr);
    }

    public async Task<IReadOnlyList<ReturnRequestDto>> GetAllReturnRequestsAsync()
    {
        var requests = await _returnRequestRepository.GetAllAsync();
        return requests.OrderByDescending(r => r.RequestedAt).Select(MapToDto).ToList();
    }

    private static ReturnRequestDto MapToDto(ReturnRequest r) => new()
    {
        Id = r.Id,
        SellerOrderId = r.SellerOrderId,
        OrderItemId = r.OrderItemId,
        UserId = r.UserId,
        ShipmentId = r.ShipmentId,
        Reason = r.Reason,
        Description = r.Description,
        ImagesJson = r.ImagesJson,
        Status = r.Status,
        RequestedAt = r.RequestedAt,
        ReviewedAt = r.ReviewedAt,
        ReviewedByUserId = r.ReviewedByUserId,
        RejectionReason = r.RejectionReason,
        ReturnShipmentId = r.ReturnShipmentId,
        RefundAmount = r.RefundAmount,
        CompletedAt = r.CompletedAt
    };
}
