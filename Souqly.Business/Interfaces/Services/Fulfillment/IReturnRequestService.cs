using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IReturnRequestService
{
    Task<ReturnRequestDto> CreateReturnRequestAsync(CreateReturnRequestDto dto);
    Task<ReturnRequestDto?> GetReturnRequestByIdAsync(int returnRequestId);
    Task<IReadOnlyList<ReturnRequestDto>> GetReturnRequestsByUserAsync(Guid userId);
    Task<IReadOnlyList<ReturnRequestDto>> GetReturnRequestsBySellerOrderAsync(int sellerOrderId);
    Task<ReturnRequestDto> ReviewReturnRequestAsync(ReviewReturnRequestDto dto);
    Task<IReadOnlyList<ReturnRequestDto>> GetAllReturnRequestsAsync();
    Task<ReturnPhotoDto> UploadReturnPhotoAsync(int returnRequestId, Guid userId, string fileUrl, string? caption);
}
