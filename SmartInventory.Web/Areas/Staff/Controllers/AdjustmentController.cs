using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class AdjustmentController : StaffBaseController
{
    private readonly IStockService _stockService;
    private readonly IStaffInventoryService _inventory;

    public AdjustmentController(IStockService stockService, IStaffInventoryService inventory)
    {
        _stockService = stockService;
        _inventory = inventory;
    }

    public async Task<IActionResult> Index(int? productId)
    {
        ViewBag.Products = await _inventory.GetBranchInventoryAsync(CurrentBusinessId, CurrentLocationId, null, null, null);
        return View(new StockOperationRequest { ProductId = productId ?? 0, Quantity = 1, Reason = "Damaged" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(StockOperationRequest request)
    {
        request.LocationId = CurrentLocationId;
        var res = await _stockService.AdjustStockAsync(CurrentBusinessId, CurrentUserId, request);
        if (res.Success)
        {
            var alertNote = res.LowStockTriggered ? " LOW-STOCK ALERT TRIGGERED!" : "";
            TempData["Success"] = res.Message + alertNote;
            return RedirectToAction("Index", new { productId = request.ProductId });
        }

        TempData["Error"] = res.Message;
        ViewBag.Products = await _inventory.GetBranchInventoryAsync(CurrentBusinessId, CurrentLocationId, null, null, null);
        return View(request);
    }
}
