using Souqly.Business.DTOs.Reviews;

namespace Souqly.Business.Interfaces.Services.Catalog;

public interface IReviewService
{
    Task<IEnumerable<ReviewDto>> GetAllReviewsAsync(bool? isHidden = null);
    Task<IEnumerable<ReviewDto>> GetProductReviewsAsync(int productId, bool includeHidden = false);

    Task<int> CreateAsync(CreateReviewDto dto, string webRootPath);

    Task SetHiddenAsync(int reviewId, bool isHidden);
}