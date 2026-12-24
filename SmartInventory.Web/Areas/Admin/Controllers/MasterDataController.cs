using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Services.Admin;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class MasterDataController : AdminBaseController
{
    private readonly IAdminService _admin;
    public MasterDataController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index()
    {
        ViewBag.Categories = await _admin.GetCategoriesAsync(CurrentBusinessId);
        ViewBag.Units = await _admin.GetUnitsAsync(CurrentBusinessId);
        ViewBag.Suppliers = await _admin.GetSuppliersAsync(CurrentBusinessId);
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(int id, string name)
    {
        var (ok, msg) = await _admin.SaveCategoryAsync(CurrentBusinessId, id, name);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var (ok, msg) = await _admin.DeleteCategoryAsync(CurrentBusinessId, id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUnit(int id, string name, string shortName)
    {
        var (ok, msg) = await _admin.SaveUnitAsync(CurrentBusinessId, id, name, shortName);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnit(int id)
    {
        var (ok, msg) = await _admin.DeleteUnitAsync(CurrentBusinessId, id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSupplier(int id, string name, string? phone, string? email)
    {
        var (ok, msg) = await _admin.SaveSupplierAsync(CurrentBusinessId, id, name, phone, email);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSupplier(int id)
    {
        var (ok, msg) = await _admin.DeleteSupplierAsync(CurrentBusinessId, id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }
}
