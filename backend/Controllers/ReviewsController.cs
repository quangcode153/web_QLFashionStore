using System.Security.Claims;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Constants;
using Shared.DTOs.Catalog;
using Shared.DTOs.Common;

namespace Backend.Controllers;

[ApiController]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    /// <summary>
    /// Lấy tổng hợp đánh giá và danh sách bình luận của toàn bộ biến thể thuộc 1 sản phẩm.
    /// </summary>
    [HttpGet("api/products/{productId:int}/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductReviews(int productId)
    {
        var result = await _reviewService.GetProductReviewsAsync(productId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Admin / Quản lý lấy toàn bộ đánh giá sản phẩm để kiểm duyệt.
    /// </summary>
    [HttpGet("api/admin/reviews")]
    [Authorize(Roles = $"{RoleConstants.AdminChuoi},{RoleConstants.QuanLyHeThong},{RoleConstants.QuanLyChiNhanh}")]
    public async Task<IActionResult> GetAllReviewsForAdmin([FromQuery] int? soSao = null, [FromQuery] string? search = null)
    {
        var result = await _reviewService.GetAllReviewsForAdminAsync(soSao, search);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Khách hàng đã mua đơn hoàn thành gửi đánh giá cho biến thể đã chọn.
    /// </summary>
    [HttpPost("api/products/{productId:int}/reviews")]
    [Authorize(Roles = RoleConstants.KhachHang)]
    public async Task<IActionResult> CreateProductReview(int productId, [FromBody] CreateProductReviewRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(ApiResponse<string>.Fail("Không xác định được tài khoản khách hàng."));
        }

        var result = await _reviewService.CreateReviewAsync(productId, userId.Value, request);
        return result.Success ? StatusCode(201, result) : BadRequest(result);
    }

    /// <summary>
    /// Xóa mềm đánh giá (Admin chuỗi hoặc chính khách hàng đã tạo).
    /// </summary>
    [HttpDelete("api/reviews/{reviewId:int}")]
    [Authorize]
    public async Task<IActionResult> DeleteReview(int reviewId)
    {
        var userId = GetCurrentUserId();
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        if (!userId.HasValue)
        {
            return Unauthorized(ApiResponse<string>.Fail("Không xác định được danh tính người dùng."));
        }

        var result = await _reviewService.DeleteReviewAsync(reviewId, userId.Value, role);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private int? GetCurrentUserId()
    {
        var claimValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return int.TryParse(claimValue, out var id) ? id : null;
    }
}
