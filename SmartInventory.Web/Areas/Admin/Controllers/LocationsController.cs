using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Services.Admin;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class LocationsController : AdminBaseController
{
    private readonly IAdminService _admin;
    public LocationsController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index()
    {
        var branches = await _admin.GetBranchesAsync(CurrentBusinessId);
        return View(branches);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, string name, bool isActive = true, bool copyExistingProducts = false)
    {
        var (ok, msg) = await _admin.SaveBranchAsync(CurrentBusinessId, id, name, isActive, copyExistingProducts);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var (ok, msg) = await _admin.ToggleBranchActiveAsync(CurrentBusinessId, id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }
}
