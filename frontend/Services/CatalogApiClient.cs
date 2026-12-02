using System.Net.Http.Json;
using Shared.DTOs.Catalog;
using Shared.DTOs.Common;

namespace Frontend.Services;

public class CatalogApiClient : ICatalogApiClient
{
    private readonly HttpClient _http;

    public CatalogApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<PagedResult<ProductListItemDto>> GetProductsAsync(ProductQueryParameters query)
    {
        var url = $"api/products?pageNumber={query.PageNumber}&pageSize={query.PageSize}&sortBy={query.SortBy}";
        if (!string.IsNullOrWhiteSpace(query.Search)) url += $"&search={Uri.EscapeDataString(query.Search)}";
        if (query.CategoryId.HasValue) url += $"&categoryId={query.CategoryId.Value}";
        if (query.BrandIds != null && query.BrandIds.Any())
        {
            foreach (var bId in query.BrandIds)
            {
                url += $"&brandIds={bId}";
            }
        }
        else if (query.BrandId.HasValue)
        {
            url += $"&brandId={query.BrandId.Value}";
        }
        if (query.MinPrice.HasValue) url += $"&minPrice={query.MinPrice.Value}";
        if (query.MaxPrice.HasValue) url += $"&maxPrice={query.MaxPrice.Value}";
        if (query.IsSale.HasValue) url += $"&isSale={query.IsSale.Value.ToString().ToLower()}";

        var resp = await _http.GetFromJsonAsync<ApiResponse<PagedResult<ProductListItemDto>>>(url);
        return resp?.Data ?? new PagedResult<ProductListItemDto>();
    }

    public async Task<IEnumerable<ProductVariantDto>> GetProductVariantsAsync(int productId)
    {
        var resp = await _http.GetFromJsonAsync<ApiResponse<IEnumerable<ProductVariantDto>>>($"api/products/{productId}/variants");
        return resp?.Data ?? Enumerable.Empty<ProductVariantDto>();
    }

    public async Task<IEnumerable<ProductImageDto>> GetProductImagesAsync(int productId)
    {
        var resp = await _http.GetFromJsonAsync<ApiResponse<IEnumerable<ProductImageDto>>>($"api/products/{productId}/images");
        return resp?.Data ?? Enumerable.Empty<ProductImageDto>();
    }

    public async Task<IEnumerable<CategoryDto>> GetCategoriesAsync()
    {
        var resp = await _http.GetFromJsonAsync<ApiResponse<IEnumerable<CategoryDto>>>("api/categories");
        return resp?.Data ?? Enumerable.Empty<CategoryDto>();
    }

    public async Task<IEnumerable<BrandDto>> GetBrandsAsync()
    {
        var resp = await _http.GetFromJsonAsync<ApiResponse<IEnumerable<BrandDto>>>("api/brands");
        return resp?.Data ?? Enumerable.Empty<BrandDto>();
    }

    public async Task<IEnumerable<BannerDto>> GetActiveBannersAsync()
    {
        try
        {
            var resp = await _http.GetFromJsonAsync<IEnumerable<BannerDto>>("api/banners");
            return resp ?? Enumerable.Empty<BannerDto>();
        }
        catch
        {
            return Enumerable.Empty<BannerDto>();
        }
    }

    public async Task<IEnumerable<BannerDto>> GetAllBannersAsync()
    {
        try
        {
            var resp = await _http.GetFromJsonAsync<IEnumerable<BannerDto>>("api/banners/all");
            return resp ?? Enumerable.Empty<BannerDto>();
        }
        catch
        {
            return Enumerable.Empty<BannerDto>();
        }
    }

    public async Task<bool> CreateBannerAsync(CreateUpdateBannerDto dto)
    {
        var resp = await _http.PostAsJsonAsync("api/banners", dto);
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateBannerAsync(int id, CreateUpdateBannerDto dto)
    {
        var resp = await _http.PutAsJsonAsync($"api/banners/{id}", dto);
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteBannerAsync(int id)
    {
        var resp = await _http.DeleteAsync($"api/banners/{id}");
        return resp.IsSuccessStatusCode;
    }

    public async Task<IEnumerable<ProductBranchStockDto>> GetProductBranchStockAsync(int productId)
    {
        try
        {
            var resp = await _http.GetFromJsonAsync<ApiResponse<IEnumerable<ProductBranchStockDto>>>($"api/products/{productId}/branch-stock");
            return resp?.Data ?? Enumerable.Empty<ProductBranchStockDto>();
        }
        catch
        {
            return Enumerable.Empty<ProductBranchStockDto>();
        }
    }

    public async Task<IEnumerable<VariantAvailabilityDto>> CheckVariantsAvailabilityAsync(IEnumerable<int> variantIds)
    {
        try
        {
            var request = new CheckVariantAvailabilityRequest { VariantIds = variantIds.ToList() };
            var resp = await _http.PostAsJsonAsync("api/products/check-availability", request);
            if (resp.IsSuccessStatusCode)
            {
                var apiRes = await resp.Content.ReadFromJsonAsync<ApiResponse<IEnumerable<VariantAvailabilityDto>>>();
                return apiRes?.Data ?? Enumerable.Empty<VariantAvailabilityDto>();
            }
            return Enumerable.Empty<VariantAvailabilityDto>();
        }
        catch
        {
            return Enumerable.Empty<VariantAvailabilityDto>();
        }
    }

    public async Task<ProductReviewSummaryDto> GetProductReviewsAsync(int productId)
    {
        try
        {
            var resp = await _http.GetFromJsonAsync<ApiResponse<ProductReviewSummaryDto>>($"api/products/{productId}/reviews");
            return resp?.Data ?? new ProductReviewSummaryDto { MaSanPham = productId };
        }
        catch
        {
            return new ProductReviewSummaryDto { MaSanPham = productId };
        }
    }

    public async Task<ApiResponse<ProductReviewDto>> CreateProductReviewAsync(int productId, CreateProductReviewRequest request)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync($"api/products/{productId}/reviews", request);
            var body = await resp.Content.ReadFromJsonAsync<ApiResponse<ProductReviewDto>>();
            return body ?? ApiResponse<ProductReviewDto>.Fail("Không thể gửi đánh giá lúc này.");
        }
        catch (Exception ex)
        {
            return ApiResponse<ProductReviewDto>.Fail($"Lỗi kết nối: {ex.Message}");
        }
    }

    public async Task<bool> DeleteProductReviewAsync(int reviewId)
    {
        try
        {
            var resp = await _http.DeleteAsync($"api/reviews/{reviewId}");
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
