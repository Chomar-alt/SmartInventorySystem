using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Services.Common;
using SmartInventory.Domain.Services.Staff;

namespace SmartInventory.Web.Areas.Staff.Controllers;

public class ProfileController : StaffBaseController
{
    private readonly IStaffInventoryService _inventory;
    private readonly IAuthService _auth;

    public ProfileController(IStaffInventoryService inventory, IAuthService auth)
    {
        _inventory = inventory;
        _auth = auth;
    }

    public async Task<IActionResult> Index()
    {
        var profile = await _inventory.GetProfileAsync(CurrentUserId);
        return View(profile);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (newPassword != confirmPassword)
        {
            TempData["Error"] = "New password and confirm password do not match.";
            return RedirectToAction("Index");
        }

        var (ok, msg) = await _auth.ChangePasswordAsync(CurrentUserId, currentPassword, newPassword);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }
}
