using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Helpers;
using SmartInventory.Domain.Services.Admin;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class ReportsController : AdminBaseController
{
    private readonly IAdminService _admin;
    public ReportsController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index(int? locationId, DateTime? fromDate, DateTime? toDate, string? type, string? search)
    {
        ViewBag.LocationId = locationId;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Type = type;
        ViewBag.Search = search;
        ViewBag.Locations = await _admin.GetActiveLocationsAsync(CurrentBusinessId);
        ViewBag.Forecast = await _admin.GetStockoutForecastAsync(CurrentBusinessId, locationId);

        var logs = await _admin.GetGlobalTransactionsAsync(CurrentBusinessId, locationId, fromDate, toDate, type, search);
        return View(logs);
    }

    public async Task<IActionResult> ExportAuditCsv(int? locationId, DateTime? fromDate, DateTime? toDate, string? type, string? search)
    {
        var logs = await _admin.GetGlobalTransactionsAsync(CurrentBusinessId, locationId, fromDate, toDate, type, search);
        var bytes = ReportExportHelper.BuildCsvBytes(
            new[] { "Date (UTC)", "Branch", "SKU", "Product", "Type", "Reason", "Quantity", "Before", "After", "User", "Notes" },
            logs.Select(x => new[]
            {
                x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                x.LocationName, x.Sku, x.ProductName, x.TransactionType, x.Reason,
                x.Quantity.ToString(), x.StockBefore.ToString(), x.StockAfter.ToString(),
                x.UserName, x.Notes ?? ""
            }));
        return File(bytes, "text/csv", $"AuditLog_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }

    public async Task<IActionResult> ExportForecastCsv(int? locationId)
    {
        var rows = await _admin.GetStockoutForecastAsync(CurrentBusinessId, locationId);
        var bytes = ReportExportHelper.BuildCsvBytes(
            new[] { "Branch", "SKU", "Product", "Current Stock", "Min Threshold", "Avg Daily Out (30d)", "Est. Days Left", "Suggested Reorder Qty" },
            rows.Select(x => new[]
            {
                x.LocationName, x.Sku, x.ProductName,
                x.CurrentStock.ToString(), x.MinThreshold.ToString(),
                x.AvgDailyUsage30Days.ToString("0.00"),
                x.EstimatedDaysLeft?.ToString() ?? "N/A",
                x.SuggestedReorderQty.ToString()
            }));
        return File(bytes, "text/csv", $"StockoutForecast_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }
}
