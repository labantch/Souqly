using Souqly.Business.DTOs.Reviews;

namespace Souqly.Business.Interfaces.Repositories;

public interface IReviewRepository
{
    Task<IEnumerable<ReviewDto>> GetProductReviewsAsync(int productId, bool includeHidden = false);

    Task<IEnumerable<ReviewDto>> GetAllReviewsAsync(bool? isHidden = null);
    Task<bool> IsEligibleOrderAsync(int sellerOrderId, Guid userId, int productId);
    Task<bool> HasAlreadyReviewedAsync(int productId, Guid userId, int sellerOrderId);
}