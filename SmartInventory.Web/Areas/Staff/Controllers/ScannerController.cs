using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class ScannerController : StaffBaseController
{
    private readonly IStaffInventoryService _inventory;
    private readonly IStockService _stockService;

    public ScannerController(IStaffInventoryService inventory, IStockService stockService)
    {
        _inventory = inventory;
        _stockService = stockService;
    }

    public async Task<IActionResult> Index(string? code)
    {
        ViewBag.Code = code;
        CrossBranchProductDto? found = null;
        if (!string.IsNullOrWhiteSpace(code))
        {
            found = await _inventory.LookupByCodeAsync(CurrentBusinessId, CurrentLocationId, code);
            if (found == null) ViewBag.NotFoundMsg = $"No active product matched '{code}'.";
        }
        return View(found);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAction(string mode, int productId, int quantity, string reason, string? notes, string code)
    {
        var req = new StockOperationRequest
        {
            LocationId = CurrentLocationId,
            ProductId = productId,
            Quantity = quantity,
            Reason = reason,
            Notes = string.IsNullOrWhiteSpace(notes) ? "Quick Scanner Station" : notes
        };

        var res = mode == "IN"
            ? await _stockService.StockInAsync(CurrentBusinessId, CurrentUserId, req)
            : await _stockService.StockOutAsync(CurrentBusinessId, CurrentUserId, req);

        TempData[res.Success ? "Success" : "Error"] = res.Message + (res.LowStockTriggered ? " LOW-STOCK ALERT TRIGGERED!" : "");
        return RedirectToAction("Index", new { code });
    }
}
