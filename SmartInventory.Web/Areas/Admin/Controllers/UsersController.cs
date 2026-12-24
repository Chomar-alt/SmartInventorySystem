using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Admin;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class UsersController : AdminBaseController
{
    private readonly IAdminService _admin;
    public UsersController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index()
    {
        ViewBag.Locations = await _admin.GetActiveLocationsAsync(CurrentBusinessId);
        var users = await _admin.GetUsersAsync(CurrentBusinessId);
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(UserFormDto dto)
    {
        var (ok, msg) = await _admin.SaveUserAsync(CurrentBusinessId, dto);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string newPassword)
    {
        var (ok, msg) = await _admin.ResetUserPasswordAsync(CurrentBusinessId, id, newPassword);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var (ok, msg) = await _admin.ToggleUserActiveAsync(CurrentBusinessId, id, CurrentUserId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }
}
