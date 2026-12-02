using System;
using System.Collections.Generic;
using System.Text;
using Backend.Services;
using FluentAssertions;
using Shared.DTOs.Order;
using Shared.DTOs.Report;
using Xunit;

namespace Backend.Tests.UnitTests.Reports;

public class ExportServiceTests
{
    private readonly ExportService _service = new();

    [Fact(DisplayName = "UNIT-EXP-01a: GenerateOrderInvoicePdf với receipt null ném ArgumentNullException")]
    public void GenerateOrderInvoicePdf_NullReceipt_Throws()
    {
        Action act = () => _service.GenerateOrderInvoicePdf(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact(DisplayName = "UNIT-EXP-01b: GenerateRevenueExcel với fromDate > toDate ném ArgumentException")]
    public void GenerateRevenueExcel_InvalidDateRange_Throws()
    {
        Action act = () => _service.GenerateRevenueExcel(
            Array.Empty<DailyRevenueReportDto>(),
            Array.Empty<TopSellingProductDto>(),
            Array.Empty<BranchSalesLeaderboardDto>(),
            new DateTime(2026, 12, 10),
            new DateTime(2026, 12, 1));

        act.Should().Throw<ArgumentException>();
    }

    [Fact(DisplayName = "UNIT-EXP-02: GenerateRevenueExcel trả về file .xlsx hợp lệ (PK header)")]
    public void GenerateRevenueExcel_ValidData_ReturnsValidXlsxBytes()
    {
        var daily = new List<DailyRevenueReportDto>
        {
            new() { NgayBan = new DateTime(2026, 12, 1), TongSoDon = 5, SoDonHoan = 1, TongTienHang = 2000000m, TongTienGiam = 100000m, TongTienHoan = 200000m, DoanhThuThucTe = 1700000m }
        };
        var top = new List<TopSellingProductDto>
        {
            new() { MaSanPham = 1, TenSanPham = "Áo Thun Cotton", TenDanhMuc = "Áo Thun", TongSoLuongDaBan = 12, TongDoanhThuMangLai = 1800000m }
        };
        var branches = new List<BranchSalesLeaderboardDto>
        {
            new() { MaChiNhanh = 1, TenChiNhanh = "QF Sư Vạn Hạnh", LoaiChiNhanh = "Cửa hàng bán lẻ", TongSoDon = 5, TongDoanhThu = 1700000m, TyLeDongGop = 100m }
        };

        var bytes = _service.GenerateRevenueExcel(daily, top, branches, new DateTime(2026, 11, 25), new DateTime(2026, 12, 2));

        bytes.Should().NotBeNull();
        bytes.Length.Should().BeGreaterThan(100);
        // .xlsx is a ZIP archive starting with 'P' 'K'
        bytes[0].Should().Be(0x50);
        bytes[1].Should().Be(0x4B);
    }

    [Fact(DisplayName = "UNIT-EXP-03: GenerateOrderInvoicePdf trả về file .pdf hợp lệ (%PDF- header)")]
    public void GenerateOrderInvoicePdf_ValidReceipt_ReturnsValidPdfBytes()
    {
        var receipt = new ReceiptPrintDto
        {
            MaHoaDon = 101,
            NgayLapHoaDon = new DateTime(2026, 12, 2, 14, 30, 0),
            TenKhachHang = "Nguyễn Văn Khách",
            SdtKhachHang = "0901234567",
            ThuNgan = "Trần Thu Ngân",
            TenKhuyenMai = "GIAM10",
            TienHang = 500000m,
            TienGiamGia = 50000m,
            TongThanhToan = 450000m,
            TrangThai = "Đã hoàn thành",
            PhuongThucThanhToan = "TIEN_MAT",
            Items = new List<ReceiptItemDto>
            {
                new() { TenSanPham = "Áo Polo QF", MauSac = "Đen", KichCo = "L", SoLuong = 2, DonGia = 250000m, ThanhTien = 500000m }
            }
        };

        var bytes = _service.GenerateOrderInvoicePdf(receipt);

        bytes.Should().NotBeNull();
        bytes.Length.Should().BeGreaterThan(100);
        Encoding.ASCII.GetString(bytes, 0, 5).Should().Be("%PDF-");
    }
}
