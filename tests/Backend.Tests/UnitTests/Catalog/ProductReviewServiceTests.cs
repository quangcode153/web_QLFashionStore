using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Backend.Repositories;
using Backend.Services;
using FluentAssertions;
using Moq;
using Shared.DTOs.Catalog;
using Xunit;

namespace Backend.Tests.UnitTests.Catalog;

public class ProductReviewServiceTests
{
    private readonly Mock<IReviewRepository> _mockRepo;
    private readonly ReviewService _service;

    public ProductReviewServiceTests()
    {
        _mockRepo = new Mock<IReviewRepository>();
        _service = new ReviewService(_mockRepo.Object);
    }

    [Theory(DisplayName = "UNIT-REV-01: Từ chối dữ liệu đánh giá không hợp lệ (sao ngoài 1..5, biến thể <= 0, XSS)")]
    [InlineData(1, 10, 0, "Bình thường")]
    [InlineData(1, 10, 6, "Quá tốt")]
    [InlineData(1, 0, 5, "Thiếu biến thể")]
    [InlineData(0, 10, 5, "Thiếu sản phẩm")]
    [InlineData(1, 10, 5, "<script>alert(1)</script>")]
    public async Task CreateReviewAsync_InvalidInput_ReturnsFail(int productId, int variantId, int stars, string content)
    {
        var req = new CreateProductReviewRequest
        {
            MaBienThe = variantId,
            SoSao = stars,
            NoiDung = content
        };

        var result = await _service.CreateReviewAsync(productId, 100, req);

        result.Success.Should().BeFalse();
        _mockRepo.Verify(r => r.CreateReviewAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CreateProductReviewRequest>()), Times.Never);
    }

    [Fact(DisplayName = "UNIT-REV-02a: Từ chối nếu biến thể không thuộc sản phẩm")]
    public async Task CreateReviewAsync_VariantNotBelongToProduct_ReturnsFail()
    {
        _mockRepo.Setup(r => r.VariantBelongsToProductAsync(99, 1)).ReturnsAsync(false);

        var result = await _service.CreateReviewAsync(1, 100, new CreateProductReviewRequest
        {
            MaBienThe = 99,
            SoSao = 5,
            NoiDung = "Áo đẹp"
        });

        result.Success.Should().BeFalse();
    }

    [Fact(DisplayName = "UNIT-REV-02b: Từ chối nếu khách chưa mua đơn hoàn thành chứa biến thể này hoặc đã đánh giá rồi")]
    public async Task CreateReviewAsync_NoEligibleCompletedOrder_ReturnsFail()
    {
        _mockRepo.Setup(r => r.VariantBelongsToProductAsync(10, 1)).ReturnsAsync(true);
        _mockRepo.Setup(r => r.FindEligibleOrderIdForReviewAsync(100, 10)).ReturnsAsync((int?)null);

        var result = await _service.CreateReviewAsync(1, 100, new CreateProductReviewRequest
        {
            MaBienThe = 10,
            SoSao = 5,
            NoiDung = "Rất hài lòng"
        });

        result.Success.Should().BeFalse();
        _mockRepo.Verify(r => r.CreateReviewAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CreateProductReviewRequest>()), Times.Never);
    }

    [Fact(DisplayName = "UNIT-REV-02c: Khách đã mua đơn hoàn thành gửi đánh giá hợp lệ thành công")]
    public async Task CreateReviewAsync_EligibleOrder_Succeeds()
    {
        var req = new CreateProductReviewRequest { MaBienThe = 10, SoSao = 5, NoiDung = "Vải mát, đúng size L" };
        _mockRepo.Setup(r => r.VariantBelongsToProductAsync(10, 1)).ReturnsAsync(true);
        _mockRepo.Setup(r => r.FindEligibleOrderIdForReviewAsync(100, 10)).ReturnsAsync(501);
        _mockRepo.Setup(r => r.CreateReviewAsync(100, 501, req)).ReturnsAsync(77);
        _mockRepo.Setup(r => r.GetReviewByIdAsync(77)).ReturnsAsync(new ProductReviewDto
        {
            MaDanhGia = 77,
            MaBienThe = 10,
            MaSanPham = 1,
            MaKhachHang = 100,
            TenKhachHang = "Nguyễn Văn A",
            MauSac = "Đen",
            KichCo = "L",
            SoSao = 5,
            NoiDung = "Vải mát, đúng size L",
            NgayDanhGia = DateTime.UtcNow
        });

        var result = await _service.CreateReviewAsync(1, 100, req);

        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.TenBienThe.Should().Be("Đen / Size L");
    }

    [Fact(DisplayName = "UNIT-REV-03: Tổng hợp chung điểm trung bình cho nhiều biến thể cùng sản phẩm")]
    public async Task GetProductReviewsAsync_MultipleVariants_AggregatesSummaryAndKeepsVariantLabel()
    {
        _mockRepo.Setup(r => r.GetReviewsByProductIdAsync(1)).ReturnsAsync(new List<ProductReviewDto>
        {
            new() { MaDanhGia = 1, MaSanPham = 1, MaBienThe = 10, MauSac = "Đen", KichCo = "L", SoSao = 5, TenKhachHang = "Khách A" },
            new() { MaDanhGia = 2, MaSanPham = 1, MaBienThe = 11, MauSac = "Trắng", KichCo = "M", SoSao = 4, TenKhachHang = "Khách B" }
        });

        var result = await _service.GetProductReviewsAsync(1);

        result.Success.Should().BeTrue();
        result.Data!.TongDanhGia.Should().Be(2);
        result.Data.DiemTrungBinh.Should().Be(4.5);
        result.Data.DanhSachDanhGia[0].TenBienThe.Should().Be("Đen / Size L");
        result.Data.DanhSachDanhGia[1].TenBienThe.Should().Be("Trắng / Size M");
    }

    [Theory(DisplayName = "UNIT-REV-04: Ma trận phân quyền xóa đánh giá (AdminChuoi hoặc chính chủ mới được xóa)")]
    [InlineData(100, "Khách hàng", true)]
    [InlineData(200, "Khách hàng", false)]
    [InlineData(1, "Admin chuỗi", true)]
    [InlineData(2, "Nhân viên bán hàng", false)]
    public async Task DeleteReviewAsync_RbacMatrix_EnforcesOwnershipOrAdmin(int actorId, string role, bool expectedSuccess)
    {
        _mockRepo.Setup(r => r.GetReviewByIdAsync(77)).ReturnsAsync(new ProductReviewDto
        {
            MaDanhGia = 77,
            MaKhachHang = 100
        });
        _mockRepo.Setup(r => r.SoftDeleteReviewAsync(77)).ReturnsAsync(true);

        var result = await _service.DeleteReviewAsync(77, actorId, role);

        result.Success.Should().Be(expectedSuccess);
    }

    [Fact(DisplayName = "UNIT-REV-05: Admin lấy danh sách đánh giá kèm tên sản phẩm và lọc theo sao")]
    public async Task GetAllReviewsForAdminAsync_ValidFilter_ReturnsList()
    {
        _mockRepo.Setup(r => r.GetAllReviewsForAdminAsync(5, "Polo")).ReturnsAsync(new List<ProductReviewDto>
        {
            new() { MaDanhGia = 1, MaSanPham = 1, TenSanPham = "Áo Polo QF", MauSac = "Đen", KichCo = "L", SoSao = 5, TenKhachHang = "Nguyễn An" }
        });

        var result = await _service.GetAllReviewsForAdminAsync(5, "Polo");

        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
        result.Data![0].TenSanPham.Should().Be("Áo Polo QF");
        result.Data![0].TenBienThe.Should().Be("Đen / Size L");
    }
}
