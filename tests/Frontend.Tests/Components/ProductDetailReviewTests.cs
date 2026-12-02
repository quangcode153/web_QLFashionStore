using System;
using System.Collections.Generic;
using Bunit;
using FluentAssertions;
using Frontend.Pages;
using Frontend.Services;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.DTOs.Catalog;
using Xunit;

namespace Frontend.Tests.Components;

public class ProductDetailReviewTests : BunitContext
{
    private readonly Mock<ICatalogApiClient> _mockCatalogApi = new();
    private readonly Mock<ICartService> _mockCartService = new();
    private readonly Mock<IToastService> _mockToastService = new();

    public ProductDetailReviewTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(_mockCatalogApi.Object);
        Services.AddSingleton(_mockCartService.Object);
        Services.AddSingleton(_mockToastService.Object);
    }

    [Fact(DisplayName = "BUNIT-REV-01: ProductDetail hiển thị chung điểm đánh giá và tag phân loại biến thể ở cuối mỗi bình luận")]
    public void ProductDetail_RendersAggregatedReviewsWithVariantTag()
    {
        _mockCatalogApi.Setup(c => c.GetProductVariantsAsync(1)).ReturnsAsync(new List<ProductVariantDto>
        {
            new() { MaBienThe = 10, MaSanPham = 1, TenSanPham = "Áo Polo QF", MauSac = "Đen", KichCo = "L", GiaBan = 250000, SoLuongTon = 10 },
            new() { MaBienThe = 11, MaSanPham = 1, TenSanPham = "Áo Polo QF", MauSac = "Trắng", KichCo = "M", GiaBan = 250000, SoLuongTon = 5 }
        });
        _mockCatalogApi.Setup(c => c.GetProductImagesAsync(1)).ReturnsAsync(new List<ProductImageDto>());
        _mockCatalogApi.Setup(c => c.GetProductReviewsAsync(1)).ReturnsAsync(new ProductReviewSummaryDto
        {
            MaSanPham = 1,
            DiemTrungBinh = 4.5,
            TongDanhGia = 2,
            DanhSachDanhGia = new List<ProductReviewDto>
            {
                new() { MaDanhGia = 1, MaSanPham = 1, MaBienThe = 10, MauSac = "Đen", KichCo = "L", SoSao = 5, TenKhachHang = "Nguyễn An", NoiDung = "Áo mặc rất mát", NgayDanhGia = DateTime.UtcNow },
                new() { MaDanhGia = 2, MaSanPham = 1, MaBienThe = 11, MauSac = "Trắng", KichCo = "M", SoSao = 4, TenKhachHang = "Trần Bình", NoiDung = "Form đẹp", NgayDanhGia = DateTime.UtcNow }
            }
        });

        var cut = Render<ProductDetail>(p => p.Add(x => x.id, 1));

        cut.Markup.Should().Contain("4.5/5");
        cut.Markup.Should().Contain("2 lượt đánh giá cho tất cả phân loại");
        cut.Markup.Should().Contain("Phân loại: Đen / Size L");
        cut.Markup.Should().Contain("Phân loại: Trắng / Size M");
    }

    [Fact(DisplayName = "BUNIT-REV-02: Admin ReviewManagement hiển thị danh sách đánh giá kèm tên sản phẩm và phân loại")]
    public void AdminReviewManagement_RendersReviewsList()
    {
        var mockAdminApi = new Mock<IAdminApiClient>();
        mockAdminApi.Setup(a => a.GetAllReviewsForAdminAsync(null, ""))
            .ReturnsAsync(new List<ProductReviewDto>
            {
                new() { MaDanhGia = 5, MaSanPham = 1, TenSanPham = "Áo Polo QF", MauSac = "Xanh", KichCo = "XL", SoSao = 5, TenKhachHang = "Lê Minh", NoiDung = "Rất đẹp", NgayDanhGia = DateTime.UtcNow }
            });
        Services.AddSingleton(mockAdminApi.Object);

        var cut = Render<Frontend.Pages.Admin.ReviewManagement>();

        cut.Markup.Should().Contain("QUẢN LÝ ĐÁNH GIÁ SẢN PHẨM");
        cut.Markup.Should().Contain("Áo Polo QF");
        cut.Markup.Should().Contain("Xanh / Size XL");
        cut.Markup.Should().Contain("Lê Minh");
    }

    [Fact(DisplayName = "BUNIT-REV-03: OrderHistory chỉ hiển thị nút Đánh giá bên cạnh đơn Đã hoàn thành")]
    public void OrderHistory_RendersReviewButtonOnlyForCompletedOrders()
    {
        var mockCustomerApi = new Mock<ICustomerApiClient>();
        mockCustomerApi.Setup(c => c.GetOrderHistoryAsync()).ReturnsAsync(new List<global::Shared.DTOs.Customer.CustomerOrderHistoryItemDto>
        {
            new() { MaHoaDon = 101, TrangThai = "Đã hoàn thành", TongThanhToan = 300000, NgayLapHoaDon = DateTime.UtcNow },
            new() { MaHoaDon = 102, TrangThai = "Chờ xử lý", TongThanhToan = 200000, NgayLapHoaDon = DateTime.UtcNow }
        });
        Services.AddSingleton(mockCustomerApi.Object);

        var cut = Render<Frontend.Pages.Customer.OrderHistory>();

        cut.FindAll("button.btn-open-review-modal").Count.Should().Be(1);
    }
}
