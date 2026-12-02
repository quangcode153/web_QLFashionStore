using System;
using System.Collections.Generic;

namespace Shared.DTOs.Catalog;

public class ProductReviewDto
{
    public int MaDanhGia { get; set; }
    public int MaBienThe { get; set; }
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public int MaKhachHang { get; set; }
    public string TenKhachHang { get; set; } = string.Empty;
    public string MauSac { get; set; } = string.Empty;
    public string KichCo { get; set; } = string.Empty;
    public string TenBienThe => string.IsNullOrWhiteSpace(MauSac) && string.IsNullOrWhiteSpace(KichCo)
        ? string.Empty
        : $"{MauSac} / Size {KichCo}";
    public int SoSao { get; set; }
    public string? NoiDung { get; set; }
    public string? HinhAnhUrl { get; set; }
    public DateTime NgayDanhGia { get; set; }
}

public class ProductReviewSummaryDto
{
    public int MaSanPham { get; set; }
    public double DiemTrungBinh { get; set; }
    public int TongDanhGia { get; set; }
    public List<ProductReviewDto> DanhSachDanhGia { get; set; } = new();
}

public class CreateProductReviewRequest
{
    public int MaBienThe { get; set; }
    public int SoSao { get; set; }
    public string? NoiDung { get; set; }
    public string? HinhAnhUrl { get; set; }
}
