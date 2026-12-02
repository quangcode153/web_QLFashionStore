using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Backend.Repositories;
using Shared.Constants;
using Shared.DTOs.Catalog;
using Shared.DTOs.Common;

namespace Backend.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepository;

    public ReviewService(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public async Task<ApiResponse<ProductReviewSummaryDto>> GetProductReviewsAsync(int productId)
    {
        if (productId <= 0)
        {
            return ApiResponse<ProductReviewSummaryDto>.Fail("Mã sản phẩm không hợp lệ.");
        }

        var list = (await _reviewRepository.GetReviewsByProductIdAsync(productId)).ToList();
        var summary = new ProductReviewSummaryDto
        {
            MaSanPham = productId,
            TongDanhGia = list.Count,
            DiemTrungBinh = list.Count > 0 ? Math.Round(list.Average(r => r.SoSao), 1) : 0,
            DanhSachDanhGia = list
        };

        return ApiResponse<ProductReviewSummaryDto>.Ok(summary);
    }

    public async Task<ApiResponse<List<ProductReviewDto>>> GetAllReviewsForAdminAsync(int? soSao = null, string? search = null)
    {
        if (soSao.HasValue && (soSao.Value < 1 || soSao.Value > 5))
        {
            return ApiResponse<List<ProductReviewDto>>.Fail("Số sao lọc phải nằm trong khoảng 1 đến 5.");
        }

        var list = (await _reviewRepository.GetAllReviewsForAdminAsync(soSao, search)).ToList();
        return ApiResponse<List<ProductReviewDto>>.Ok(list);
    }

    public async Task<ApiResponse<ProductReviewDto>> CreateReviewAsync(int productId, int customerId, CreateProductReviewRequest request)
    {
        if (productId <= 0 || customerId <= 0 || request == null || request.MaBienThe <= 0)
        {
            return ApiResponse<ProductReviewDto>.Fail("Thông tin sản phẩm hoặc biến thể đánh giá không hợp lệ.");
        }

        if (request.SoSao < 1 || request.SoSao > 5)
        {
            return ApiResponse<ProductReviewDto>.Fail("Số sao đánh giá phải nằm trong khoảng từ 1 đến 5.");
        }

        if (!string.IsNullOrEmpty(request.NoiDung))
        {
            if (request.NoiDung.Length > 1000)
            {
                return ApiResponse<ProductReviewDto>.Fail("Nội dung đánh giá không được vượt quá 1000 ký tự.");
            }
            if (request.NoiDung.Contains("<script", StringComparison.OrdinalIgnoreCase) ||
                request.NoiDung.Contains("javascript:", StringComparison.OrdinalIgnoreCase))
            {
                return ApiResponse<ProductReviewDto>.Fail("Nội dung đánh giá chứa ký tự không an toàn.");
            }
        }

        var belongs = await _reviewRepository.VariantBelongsToProductAsync(request.MaBienThe, productId);
        if (!belongs)
        {
            return ApiResponse<ProductReviewDto>.Fail("Biến thể sản phẩm không tồn tại hoặc không thuộc sản phẩm này.");
        }

        var eligibleOrderId = await _reviewRepository.FindEligibleOrderIdForReviewAsync(customerId, request.MaBienThe);
        if (!eligibleOrderId.HasValue)
        {
            return ApiResponse<ProductReviewDto>.Fail("Bạn chỉ có thể đánh giá sau khi đã mua và hoàn thành đơn hàng chứa phân loại này (mỗi đơn 1 lần).");
        }

        var newId = await _reviewRepository.CreateReviewAsync(customerId, eligibleOrderId.Value, request);
        var created = await _reviewRepository.GetReviewByIdAsync(newId);
        if (created == null)
        {
            return ApiResponse<ProductReviewDto>.Fail("Không thể tải lại đánh giá vừa tạo.");
        }

        return ApiResponse<ProductReviewDto>.Ok(created, "Cảm ơn bạn đã gửi đánh giá sản phẩm.");
    }

    public async Task<ApiResponse<bool>> DeleteReviewAsync(int reviewId, int actorId, string actorRole)
    {
        if (reviewId <= 0)
        {
            return ApiResponse<bool>.Fail("Mã đánh giá không hợp lệ.");
        }

        var existing = await _reviewRepository.GetReviewByIdAsync(reviewId);
        if (existing == null)
        {
            return ApiResponse<bool>.Fail("Không tìm thấy đánh giá.");
        }

        var isAdmin = string.Equals(actorRole, RoleConstants.AdminChuoi, StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(actorRole, RoleConstants.QuanLyHeThong, StringComparison.OrdinalIgnoreCase);
        var isOwner = string.Equals(actorRole, RoleConstants.KhachHang, StringComparison.OrdinalIgnoreCase) &&
                      existing.MaKhachHang == actorId;

        if (!isAdmin && !isOwner)
        {
            return ApiResponse<bool>.Fail("Bạn không có quyền xóa đánh giá này.");
        }

        var deleted = await _reviewRepository.SoftDeleteReviewAsync(reviewId);
        return deleted
            ? ApiResponse<bool>.Ok(true, "Đã xóa đánh giá.")
            : ApiResponse<bool>.Fail("Xóa đánh giá thất bại.");
    }
}
