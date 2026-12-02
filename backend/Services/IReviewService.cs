using System.Threading.Tasks;
using Shared.DTOs.Catalog;
using Shared.DTOs.Common;

namespace Backend.Services;

public interface IReviewService
{
    Task<ApiResponse<ProductReviewSummaryDto>> GetProductReviewsAsync(int productId);
    Task<ApiResponse<ProductReviewDto>> CreateReviewAsync(int productId, int customerId, CreateProductReviewRequest request);
    Task<ApiResponse<bool>> DeleteReviewAsync(int reviewId, int actorId, string actorRole);
}
