using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Admin;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class AlertsController : AdminBaseController
{
    private readonly IAdminService _admin;
    private readonly IStockService _stockService;

    public AlertsController(IAdminService admin, IStockService stockService)
    {
        _admin = admin;
        _stockService = stockService;
    }

    public async Task<IActionResult> Index(string? status, int? locationId)
    {
        ViewBag.Status = status;
        ViewBag.LocationId = locationId;
        ViewBag.Locations = await _admin.GetActiveLocationsAsync(CurrentBusinessId);
        var alerts = await _admin.GetGlobalAlertsAsync(CurrentBusinessId, status, locationId);
        return View(alerts);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status)
    {
        var (ok, msg) = await _admin.UpdateAlertStatusAsync(CurrentBusinessId, id, status);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RetryNotify(int id)
    {
        var (ok, msg) = await _admin.RetryAlertNotificationsAsync(CurrentBusinessId, id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickRestock(int locationId, int productId, int quantity)
    {
        var res = await _stockService.StockInAsync(CurrentBusinessId, CurrentUserId, new StockOperationRequest
        {
            LocationId = locationId,
            ProductId = productId,
            Quantity = quantity,
            Reason = "Purchase",
            Notes = "Admin Quick Restock from Alert Center"
        });
        TempData[res.Success ? "Success" : "Error"] = res.Message + (res.AlertResolved ? " Alert auto-resolved!" : "");
        return RedirectToAction("Index");
    }
}
