using System.Collections.Generic;
using System.Threading.Tasks;
using Backend.Database;
using Dapper;
using Shared.DTOs.Catalog;

namespace Backend.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ReviewRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<ProductReviewDto>> GetReviewsByProductIdAsync(int productId)
    {
        const string sql = @"
            SELECT
                dg.ma_danh_gia AS MaDanhGia,
                dg.ma_bien_the AS MaBienThe,
                bt.ma_san_pham AS MaSanPham,
                dg.ma_khach_hang AS MaKhachHang,
                ISNULL(kh.ten_khach_hang, N'Khách hàng QF') AS TenKhachHang,
                bt.mau_sac AS MauSac,
                bt.kich_co AS KichCo,
                dg.so_sao AS SoSao,
                dg.noi_dung AS NoiDung,
                dg.hinh_anh_url AS HinhAnhUrl,
                dg.ngay_danh_gia AS NgayDanhGia
            FROM DanhGiaSanPham dg
            INNER JOIN BienTheSanPham bt ON dg.ma_bien_the = bt.ma_bien_the
            LEFT JOIN KhachHang kh ON dg.ma_khach_hang = kh.ma_khach_hang
            WHERE bt.ma_san_pham = @ProductId AND dg.da_xoa = 0
            ORDER BY dg.ngay_danh_gia DESC, dg.ma_danh_gia DESC";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<ProductReviewDto>(sql, new { ProductId = productId });
    }

    public async Task<IEnumerable<ProductReviewDto>> GetAllReviewsForAdminAsync(int? soSao = null, string? search = null)
    {
        const string sql = @"
            SELECT
                dg.ma_danh_gia AS MaDanhGia,
                dg.ma_bien_the AS MaBienThe,
                bt.ma_san_pham AS MaSanPham,
                ISNULL(sp.ten_san_pham, N'Sản phẩm QF') AS TenSanPham,
                dg.ma_khach_hang AS MaKhachHang,
                ISNULL(kh.ten_khach_hang, N'Khách hàng QF') AS TenKhachHang,
                bt.mau_sac AS MauSac,
                bt.kich_co AS KichCo,
                dg.so_sao AS SoSao,
                dg.noi_dung AS NoiDung,
                dg.hinh_anh_url AS HinhAnhUrl,
                dg.ngay_danh_gia AS NgayDanhGia
            FROM DanhGiaSanPham dg
            INNER JOIN BienTheSanPham bt ON dg.ma_bien_the = bt.ma_bien_the
            LEFT JOIN SanPham sp ON bt.ma_san_pham = sp.ma_san_pham
            LEFT JOIN KhachHang kh ON dg.ma_khach_hang = kh.ma_khach_hang
            WHERE dg.da_xoa = 0
              AND (@SoSao IS NULL OR dg.so_sao = @SoSao)
              AND (@Search IS NULL OR sp.ten_san_pham LIKE @Search OR kh.ten_khach_hang LIKE @Search OR dg.noi_dung LIKE @Search)
            ORDER BY dg.ngay_danh_gia DESC, dg.ma_danh_gia DESC";

        var searchPattern = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<ProductReviewDto>(sql, new { SoSao = soSao, Search = searchPattern });
    }

    public async Task<bool> VariantBelongsToProductAsync(int variantId, int productId)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1 FROM BienTheSanPham
                WHERE ma_bien_the = @VariantId AND ma_san_pham = @ProductId AND ISNULL(da_xoa, 0) = 0
            ) THEN 1 ELSE 0 END";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(sql, new { VariantId = variantId, ProductId = productId });
    }

    public async Task<int?> FindEligibleOrderIdForReviewAsync(int customerId, int variantId)
    {
        const string sql = @"
            SELECT TOP 1 hd.ma_hoa_don
            FROM HoaDon hd
            INNER JOIN ChiTietHoaDon ct ON hd.ma_hoa_don = ct.ma_hoa_don
            WHERE hd.ma_khach_hang = @CustomerId
              AND hd.trang_thai = N'Đã hoàn thành'
              AND ct.ma_bien_the = @VariantId
              AND NOT EXISTS (
                  SELECT 1 FROM DanhGiaSanPham dg
                  WHERE dg.ma_hoa_don = hd.ma_hoa_don
                    AND dg.ma_bien_the = @VariantId
                    AND dg.ma_khach_hang = @CustomerId
                    AND dg.da_xoa = 0
              )
            ORDER BY hd.ngay_lap_hoa_don DESC";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<int?>(sql, new { CustomerId = customerId, VariantId = variantId });
    }

    public async Task<int> CreateReviewAsync(int customerId, int orderId, CreateProductReviewRequest request)
    {
        const string sql = @"
            INSERT INTO DanhGiaSanPham (ma_bien_the, ma_khach_hang, ma_hoa_don, so_sao, noi_dung, hinh_anh_url, ngay_danh_gia, da_xoa)
            VALUES (@MaBienThe, @CustomerId, @OrderId, @SoSao, @NoiDung, @HinhAnhUrl, GETDATE(), 0);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            request.MaBienThe,
            CustomerId = customerId,
            OrderId = orderId,
            request.SoSao,
            NoiDung = string.IsNullOrWhiteSpace(request.NoiDung) ? null : request.NoiDung.Trim(),
            HinhAnhUrl = string.IsNullOrWhiteSpace(request.HinhAnhUrl) ? null : request.HinhAnhUrl.Trim()
        });
    }

    public async Task<ProductReviewDto?> GetReviewByIdAsync(int reviewId)
    {
        const string sql = @"
            SELECT
                dg.ma_danh_gia AS MaDanhGia,
                dg.ma_bien_the AS MaBienThe,
                bt.ma_san_pham AS MaSanPham,
                dg.ma_khach_hang AS MaKhachHang,
                ISNULL(kh.ten_khach_hang, N'Khách hàng QF') AS TenKhachHang,
                bt.mau_sac AS MauSac,
                bt.kich_co AS KichCo,
                dg.so_sao AS SoSao,
                dg.noi_dung AS NoiDung,
                dg.hinh_anh_url AS HinhAnhUrl,
                dg.ngay_danh_gia AS NgayDanhGia
            FROM DanhGiaSanPham dg
            INNER JOIN BienTheSanPham bt ON dg.ma_bien_the = bt.ma_bien_the
            LEFT JOIN KhachHang kh ON dg.ma_khach_hang = kh.ma_khach_hang
            WHERE dg.ma_danh_gia = @ReviewId AND dg.da_xoa = 0";

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<ProductReviewDto>(sql, new { ReviewId = reviewId });
    }

    public async Task<bool> SoftDeleteReviewAsync(int reviewId)
    {
        const string sql = "UPDATE DanhGiaSanPham SET da_xoa = 1 WHERE ma_danh_gia = @ReviewId AND da_xoa = 0";
        using var conn = _connectionFactory.CreateConnection();
        var rows = await conn.ExecuteAsync(sql, new { ReviewId = reviewId });
        return rows > 0;
    }
}
