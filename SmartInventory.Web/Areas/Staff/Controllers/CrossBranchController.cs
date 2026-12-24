using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Helpers;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class CrossBranchController : StaffBaseController
{
    private readonly IStaffInventoryService _inventory;
    public CrossBranchController(IStaffInventoryService inventory) => _inventory = inventory;

    public async Task<IActionResult> Index(string? search, bool lowOnly, DateTime? fromDate, DateTime? toDate, string? type, string? reason)
    {
        ViewBag.Search = search;
        ViewBag.LowOnly = lowOnly;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Type = type;
        ViewBag.Reason = reason;

        ViewBag.Comparison = await _inventory.GetCrossBranchComparisonAsync(CurrentBusinessId, CurrentLocationId, search, lowOnly);
        ViewBag.Alerts = await _inventory.GetBranchAlertsAsync(CurrentBusinessId, CurrentLocationId);
        var logs = await _inventory.GetBranchTransactionsAsync(CurrentBusinessId, CurrentLocationId, fromDate, toDate, type, reason, search);
        return View(logs);
    }

    public async Task<IActionResult> ExportXlsx(DateTime? fromDate, DateTime? toDate, string? type, string? reason, string? search)
    {
        var logs = await _inventory.GetBranchTransactionsAsync(CurrentBusinessId, CurrentLocationId, fromDate, toDate, type, reason, search);
        var bytes = ReportExportHelper.BuildXlsxBytes(
            "Branch Audit Log",
            new[] { "Date (UTC)", "Branch", "SKU", "Product", "Type", "Reason", "Quantity", "Before", "After", "Staff", "Notes" },
            logs.Select(x => new[]
            {
                x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                x.LocationName, x.Sku, x.ProductName, x.TransactionType, x.Reason,
                (x.TransactionType == "IN" ? "+" : "-") + x.Quantity,
                x.StockBefore.ToString(), x.StockAfter.ToString(),
                x.UserName, x.Notes ?? ""
            }),
            new double[] { 20, 20, 18, 22, 10, 14, 12, 10, 10, 16, 30 });
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BranchHistory_{DateTime.UtcNow:yyyyMMdd_HHmm}.xlsx");
    }

    public async Task<IActionResult> ExportCsv(DateTime? fromDate, DateTime? toDate, string? type, string? reason, string? search)
    {
        var logs = await _inventory.GetBranchTransactionsAsync(CurrentBusinessId, CurrentLocationId, fromDate, toDate, type, reason, search);
        var bytes = ReportExportHelper.BuildCsvBytes(
            new[] { "Date (UTC)", "Branch", "SKU", "Product", "Type", "Reason", "Quantity", "Before", "After", "User", "Notes" },
            logs.Select(x => new[]
            {
                x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                x.LocationName, x.Sku, x.ProductName, x.TransactionType, x.Reason,
                x.Quantity.ToString(), x.StockBefore.ToString(), x.StockAfter.ToString(),
                x.UserName, x.Notes ?? ""
            }));
        return File(bytes, "text/csv", $"BranchHistory_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }

    public async Task<IActionResult> ExportStockCsv(string? search, bool lowOnly)
    {
        var comparison = await _inventory.GetCrossBranchComparisonAsync(CurrentBusinessId, CurrentLocationId, search, lowOnly);
        var branches = comparison.FirstOrDefault()?.BranchStocks ?? new();

        var headers = new List<string> { "SKU", "Product", "Unit" };
        headers.AddRange(branches.Select(b => b.LocationName));

        var rows = comparison.Select(item =>
        {
            var r = new List<string> { item.Sku, item.ProductName, item.UnitShortName };
            r.AddRange(item.BranchStocks.Select(b => b.CurrentStock.ToString()));
            return r.ToArray();
        });

        var bytes = ReportExportHelper.BuildCsvBytes(headers.ToArray(), rows);
        return File(bytes, "text/csv", $"CrossBranchStock_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }
}
