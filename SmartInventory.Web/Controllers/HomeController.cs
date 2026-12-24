using Microsoft.AspNetCore.Mvc;

namespace SmartInventory.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            if (User.IsInRole("Staff"))
                return RedirectToAction("Index", "Dashboard", new { area = "Staff" });
        }
        return RedirectToAction("Login", "Account");
    }

    [HttpPost]
    public IActionResult SetLanguage(string lang, string? returnUrl)
    {
        var value = string.Equals(lang, "mm", StringComparison.OrdinalIgnoreCase) ? "mm" : "en";
        Response.Cookies.Append(
            SmartInventory.Web.Helpers.UiLang.CookieName,
            value,
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index");
    }

    public IActionResult Error() => Content("An unexpected error occurred. Please check your database connection and try again.");
}
