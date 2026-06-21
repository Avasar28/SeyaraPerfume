using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Services;
using SeyaraPerfume.ViewModels;
using System;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SettingsController : Controller
{
    private readonly ISettingsService _settingsService;

    public SettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Site Settings";
        var model = await _settingsService.GetViewModelAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(SiteSettingsViewModel model)
    {
        // Remove model-state errors for optional/secure fields that may be left blank
        ModelState.Remove("RazorpayKeySecret");
        ModelState.Remove("SmtpPassword");
        ModelState.Remove("LogoUrl");
        ModelState.Remove("FaviconUrl");
        ModelState.Remove("WhatsAppNumber");
        ModelState.Remove("SmtpUsername");
        ModelState.Remove("SmtpFromEmail");
        ModelState.Remove("AdminEmail");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Site Settings";
            TempData["SettingsError"] = "Please fix the validation errors before saving.";
            return View("Index", model);
        }

        try
        {
            await _settingsService.SaveAsync(model);
            await _settingsService.ReloadAsync();
            TempData["SettingsSuccess"] = "All settings saved and applied successfully!";
        }
        catch (Exception ex)
        {
            TempData["SettingsError"] = $"Failed to save settings: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }
}
