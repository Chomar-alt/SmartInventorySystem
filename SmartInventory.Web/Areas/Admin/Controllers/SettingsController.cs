using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Admin;
using SmartInventory.Domain.Services.Common;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class SettingsController : AdminBaseController
{
    private readonly IAdminService _admin;
    private readonly ITelegramAlertService _telegram;
    private readonly IEmailAlertService _email;

    public SettingsController(IAdminService admin, ITelegramAlertService telegram, IEmailAlertService email)
    {
        _admin = admin;
        _telegram = telegram;
        _email = email;
    }

    public async Task<IActionResult> Index()
    {
        var model = await _admin.GetSettingsAsync(CurrentBusinessId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(WorkspaceSettingsDto dto)
    {
        dto.BusinessId = CurrentBusinessId;
        var (ok, msg) = await _admin.UpdateSettingsAsync(dto);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestTelegram()
    {
        var s = await _admin.GetSettingsAsync(CurrentBusinessId);
        var (ok, msg) = await _telegram.SendTestMessageAsync(s?.TelegramChatId, s?.Name ?? "Business");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestEmail()
    {
        var s = await _admin.GetSettingsAsync(CurrentBusinessId);
        var (ok, msg) = await _email.SendTestEmailAsync(s?.AlertEmailAddress, s?.Name ?? "Business");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }
}
