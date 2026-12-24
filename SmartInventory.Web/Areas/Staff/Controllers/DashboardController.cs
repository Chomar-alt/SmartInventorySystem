using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class DashboardController : StaffBaseController
{
    private readonly IStaffInventoryService _inventory;
    public DashboardController(IStaffInventoryService inventory) => _inventory = inventory;

    public async Task<IActionResult> Index()
    {
        var model = await _inventory.GetDashboardAsync(CurrentBusinessId, CurrentLocationId);
        return View(model);
    }
}
