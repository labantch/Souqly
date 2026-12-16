using Souqly.Business.DTOs.Hubs;

namespace Souqly.Business.Interfaces.Services.Hubs;

public interface IHubWorkflowService
{
    Task<IReadOnlyList<HubReceiptDto>> GetInboxAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<HubReceiptDto?> GetOrderAsync(Guid userId, int sellerOrderId, CancellationToken cancellationToken = default);
    Task ReceiveAsync(Guid userId, ReceiveHubOrderDto request, CancellationToken cancellationToken = default);
    Task QualityCheckAsync(Guid userId, int sellerOrderId, QualityCheckHubOrderDto request, CancellationToken cancellationToken = default);
    Task PackAsync(Guid userId, int sellerOrderId, PackHubOrderDto request, CancellationToken cancellationToken = default);
    Task DispatchAsync(Guid userId, int sellerOrderId, CancellationToken cancellationToken = default);
}
