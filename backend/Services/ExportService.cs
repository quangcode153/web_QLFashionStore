using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shared.DTOs.Order;
using Shared.DTOs.Report;

namespace Backend.Services;

public class ExportService : IExportService
{
    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateRevenueExcel(
        IEnumerable<DailyRevenueReportDto> dailyRevenues,
        IEnumerable<TopSellingProductDto> topSelling,
        IEnumerable<BranchSalesLeaderboardDto> branchSales,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
        {
            throw new ArgumentException("Từ ngày không được lớn hơn đến ngày.");
        }

        var dailyList = (dailyRevenues ?? Array.Empty<DailyRevenueReportDto>()).ToList();
        var topList = (topSelling ?? Array.Empty<TopSellingProductDto>()).ToList();
        var branchList = (branchSales ?? Array.Empty<BranchSalesLeaderboardDto>()).ToList();

        using var workbook = new XLWorkbook();

        // Sheet 1: Doanh thu theo ngày
        var wsDaily = workbook.Worksheets.Add("Doanh thu theo ngay");
        wsDaily.Cell(1, 1).Value = "BÁO CÁO DOANH THU QF NOIR FASHION";
        wsDaily.Cell(1, 1).Style.Font.Bold = true;
        wsDaily.Cell(1, 1).Style.Font.FontSize = 14;
        if (fromDate.HasValue && toDate.HasValue)
        {
            wsDaily.Cell(2, 1).Value = $"Kỳ báo cáo: {fromDate.Value:dd/MM/yyyy} - {toDate.Value:dd/MM/yyyy}";
        }

        var dailyHeaders = new[] { "Ngày bán", "Tổng đơn", "Đơn hoàn", "Đơn thành công", "Tổng tiền hàng", "Tiền giảm", "Tiền hoàn trả", "Doanh thu thực tế" };
        for (int i = 0; i < dailyHeaders.Length; i++)
        {
            var cell = wsDaily.Cell(4, i + 1);
            cell.Value = dailyHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        int row = 5;
        foreach (var item in dailyList)
        {
            wsDaily.Cell(row, 1).Value = item.NgayBan.ToString("dd/MM/yyyy");
            wsDaily.Cell(row, 2).Value = item.TongSoDon;
            wsDaily.Cell(row, 3).Value = item.SoDonHoan;
            wsDaily.Cell(row, 4).Value = item.SoDonThanhCong;
            wsDaily.Cell(row, 5).Value = item.TongTienHang;
            wsDaily.Cell(row, 6).Value = item.TongTienGiam;
            wsDaily.Cell(row, 7).Value = item.TongTienHoan;
            wsDaily.Cell(row, 8).Value = item.DoanhThuThucTe;
            row++;
        }
        wsDaily.Columns(1, 8).Width = 18;

        // Sheet 2: Top sản phẩm bán chạy
        var wsTop = workbook.Worksheets.Add("Top san pham ban chay");
        var topHeaders = new[] { "Mã SP", "Tên sản phẩm", "Danh mục", "Số lượng bán", "Doanh thu mang lại" };
        for (int i = 0; i < topHeaders.Length; i++)
        {
            var cell = wsTop.Cell(1, i + 1);
            cell.Value = topHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        row = 2;
        foreach (var p in topList)
        {
            wsTop.Cell(row, 1).Value = p.MaSanPham;
            wsTop.Cell(row, 2).Value = p.TenSanPham;
            wsTop.Cell(row, 3).Value = p.TenDanhMuc;
            wsTop.Cell(row, 4).Value = p.TongSoLuongDaBan;
            wsTop.Cell(row, 5).Value = p.TongDoanhThuMangLai;
            row++;
        }
        wsTop.Columns(1, 5).Width = 22;

        // Sheet 3: Doanh số chi nhánh
        var wsBranch = workbook.Worksheets.Add("Doanh so chi nhanh");
        var branchHeaders = new[] { "Mã CN", "Tên chi nhánh", "Loại hình", "Tổng đơn", "Tổng doanh thu", "Tỷ lệ (%)" };
        for (int i = 0; i < branchHeaders.Length; i++)
        {
            var cell = wsBranch.Cell(1, i + 1);
            cell.Value = branchHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        row = 2;
        foreach (var b in branchList)
        {
            wsBranch.Cell(row, 1).Value = b.MaChiNhanh;
            wsBranch.Cell(row, 2).Value = b.TenChiNhanh;
            wsBranch.Cell(row, 3).Value = b.LoaiChiNhanh;
            wsBranch.Cell(row, 4).Value = b.TongSoDon;
            wsBranch.Cell(row, 5).Value = b.TongDoanhThu;
            wsBranch.Cell(row, 6).Value = b.TyLeDongGop;
            row++;
        }
        wsBranch.Columns(1, 6).Width = 22;

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] GenerateOrderInvoicePdf(ReceiptPrintDto receipt)
    {
        if (receipt == null)
        {
            throw new ArgumentNullException(nameof(receipt));
        }

        var items = receipt.Items ?? new List<ReceiptItemDto>();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("QF NOIR FASHION").FontSize(18).Bold();
                            c.Item().Text("Hệ thống Thời trang Nam Chuỗi Cửa Hàng & Online").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                        row.ConstantItem(180).AlignRight().Column(c =>
                        {
                            c.Item().Text($"HÓA ĐƠN #{receipt.MaHoaDon}").FontSize(14).Bold();
                            c.Item().Text($"Ngày: {receipt.NgayLapHoaDon:dd/MM/yyyy HH:mm}").FontSize(9);
                            c.Item().Text($"Trạng thái: {receipt.TrangThai}").FontSize(9);
                        });
                    });
                    col.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingVertical(14).Column(col =>
                {
                    col.Item().PaddingBottom(10).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"Khách hàng: {receipt.TenKhachHang}").SemiBold();
                            if (!string.IsNullOrWhiteSpace(receipt.SdtKhachHang))
                                c.Item().Text($"Điện thoại: {receipt.SdtKhachHang}");
                        });
                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().Text($"Thu ngân / NV: {(string.IsNullOrWhiteSpace(receipt.ThuNgan) ? "Hệ thống" : receipt.ThuNgan)}");
                            c.Item().Text($"Thanh toán: {receipt.PhuongThucThanhToan}");
                        });
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(30);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.ConstantColumn(40);
                            columns.ConstantColumn(80);
                            columns.ConstantColumn(90);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("#").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Sản phẩm").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Phân loại").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("SL").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Đơn giá").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Thành tiền").Bold();
                        });

                        int idx = 1;
                        foreach (var item in items)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(idx++.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(item.TenSanPham);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text($"{item.MauSac} / {item.KichCo}");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text(item.SoLuong.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text($"{item.DonGia:N0} đ");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text($"{item.ThanhTien:N0} đ");
                        }
                    });

                    col.Item().PaddingTop(14).AlignRight().Column(sum =>
                    {
                        sum.Item().Text($"Tổng tiền hàng: {receipt.TienHang:N0} đ");
                        if (receipt.TienGiamGia > 0)
                            sum.Item().Text($"Giảm giá{(string.IsNullOrWhiteSpace(receipt.TenKhuyenMai) ? "" : $" ({receipt.TenKhuyenMai})")}: -{receipt.TienGiamGia:N0} đ");
                        sum.Item().PaddingTop(4).Text($"TỔNG THANH TOÁN: {receipt.TongThanhToan:N0} đ").FontSize(13).Bold();
                    });
                });

                page.Footer().AlignCenter().Text("Cảm ơn quý khách đã mua sắm tại QF NOIR FASHION!").FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        }).GeneratePdf();
    }
}
