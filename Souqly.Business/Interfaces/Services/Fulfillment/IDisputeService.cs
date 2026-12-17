using Souqly.Business.DTOs.Fulfillment;

namespace Souqly.Business.Interfaces.Services.Fulfillment;

public interface IDisputeService
{
    Task<DisputeDto> CreateDisputeAsync(CreateDisputeDto dto);
    Task<DisputeDto?> GetDisputeByIdAsync(int disputeId);
    Task<IReadOnlyList<DisputeDto>> GetDisputesByUserAsync(Guid userId);
    Task<IReadOnlyList<DisputeDto>> GetDisputesBySellerOrderAsync(int sellerOrderId);
    Task<DisputeDto> ResolveDisputeAsync(ResolveDisputeDto dto);
    Task<IReadOnlyList<DisputeDto>> GetAllDisputesAsync();
}
