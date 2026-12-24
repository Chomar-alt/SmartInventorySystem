using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Common;

namespace SmartInventory.Web.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;

    public AccountController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]
    public IActionResult Login(string? role = "Admin")
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        var expectedRole = string.Equals(role, "Staff", StringComparison.OrdinalIgnoreCase) ? "Staff" : "Admin";
        return View(new LoginRequest { ExpectedRole = expectedRole });
    }

    [HttpGet]
    public IActionResult AdminLogin() => RedirectToAction("Login", new { role = "Admin" });

    [HttpGet]
    public IActionResult StaffLogin() => RedirectToAction("Login", new { role = "Staff" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        request.ExpectedRole = string.Equals(request.ExpectedRole, "Staff", StringComparison.OrdinalIgnoreCase) ? "Staff" : "Admin";
        var (success, message, user) = await _authService.LoginAsync(request);
        if (!success || user == null)
        {
            ViewBag.Error = message;
            return View(request);
        }

        await SignInAsync(user);
        return user.Role == "Admin"
            ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
            : RedirectToAction("Index", "Dashboard", new { area = "Staff" });
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterBusinessRequest());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterBusinessRequest request)
    {
        var (success, message, user) = await _authService.RegisterBusinessAsync(request);
        if (!success || user == null)
        {
            ViewBag.Error = message;
            return View(request);
        }

        await SignInAsync(user);
        TempData["Success"] = message;
        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var role = User.IsInRole("Staff") ? "Staff" : "Admin";
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", new { role });
    }

    public IActionResult AccessDenied() => View();

    private async Task SignInAsync(AuthenticatedUserDto user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("BusinessId", user.BusinessId.ToString()),
            new("BusinessName", user.BusinessName),
            new("BranchName", user.BranchName)
        };

        if (user.LocationId.HasValue)
            claims.Add(new Claim("LocationId", user.LocationId.Value.ToString()));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
}
