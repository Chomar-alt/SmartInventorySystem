using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class InventoryController : StaffBaseController
{
    private readonly IStaffInventoryService _inventory;
    public InventoryController(IStaffInventoryService inventory) => _inventory = inventory;

    public async Task<IActionResult> Index(string? search, int? categoryId, string? status)
    {
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Status = status;
        ViewBag.Categories = await _inventory.GetCategoriesAsync(CurrentBusinessId);
        var items = await _inventory.GetBranchInventoryAsync(CurrentBusinessId, CurrentLocationId, search, categoryId, status);
        return View(items);
    }
}
