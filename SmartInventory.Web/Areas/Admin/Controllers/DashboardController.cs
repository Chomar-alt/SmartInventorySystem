using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.Services.Admin;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly IAdminService _admin;
    public DashboardController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index()
    {
        var model = await _admin.GetExecutiveDashboardAsync(CurrentBusinessId);
        return View(model);
    }
}
