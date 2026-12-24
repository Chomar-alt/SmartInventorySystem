using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class StockInController : StaffBaseController
{
    private readonly IStockService _stockService;
    private readonly IStaffInventoryService _inventory;

    public StockInController(IStockService stockService, IStaffInventoryService inventory)
    {
        _stockService = stockService;
        _inventory = inventory;
    }

    public async Task<IActionResult> Index(int? productId)
    {
        ViewBag.Products = await _inventory.GetBranchInventoryAsync(CurrentBusinessId, CurrentLocationId, null, null, null);
        return View(new StockOperationRequest { ProductId = productId ?? 0, Quantity = 1, Reason = "Purchase" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(StockOperationRequest request)
    {
        request.LocationId = CurrentLocationId;
        var res = await _stockService.StockInAsync(CurrentBusinessId, CurrentUserId, request);
        if (res.Success)
        {
            TempData["Success"] = res.Message + (res.AlertResolved ? " (Low-Stock Alert auto-resolved!)" : "");
            return RedirectToAction("Index", new { productId = request.ProductId });
        }

        TempData["Error"] = res.Message;
        ViewBag.Products = await _inventory.GetBranchInventoryAsync(CurrentBusinessId, CurrentLocationId, null, null, null);
        return View(request);
    }
}
