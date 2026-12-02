using System;
using System.Collections.Generic;
using Shared.DTOs.Order;
using Shared.DTOs.Report;

namespace Backend.Services;

public interface IExportService
{
    byte[] GenerateRevenueExcel(
        IEnumerable<DailyRevenueReportDto> dailyRevenues,
        IEnumerable<TopSellingProductDto> topSelling,
        IEnumerable<BranchSalesLeaderboardDto> branchSales,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    byte[] GenerateOrderInvoicePdf(ReceiptPrintDto receipt);
}
