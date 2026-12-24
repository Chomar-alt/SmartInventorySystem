using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartInventory.Web.Areas.Staff.Controllers;

[Area("Staff")]
[Authorize(Roles = "Staff")]
public abstract class StaffBaseController : Controller
{
    protected int CurrentBusinessId => int.Parse(User.FindFirstValue("BusinessId")!);
    protected int CurrentLocationId => int.Parse(User.FindFirstValue("LocationId")!);
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
