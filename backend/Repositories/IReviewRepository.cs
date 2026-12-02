using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.DTOs.Catalog;

namespace Backend.Repositories;

public interface IReviewRepository
{
    Task<IEnumerable<ProductReviewDto>> GetReviewsByProductIdAsync(int productId);
    Task<IEnumerable<ProductReviewDto>> GetAllReviewsForAdminAsync(int? soSao = null, string? search = null);
    Task<bool> VariantBelongsToProductAsync(int variantId, int productId);
    Task<int?> FindEligibleOrderIdForReviewAsync(int customerId, int variantId);
    Task<int> CreateReviewAsync(int customerId, int orderId, CreateProductReviewRequest request);
    Task<ProductReviewDto?> GetReviewByIdAsync(int reviewId);
    Task<bool> SoftDeleteReviewAsync(int reviewId);
}
