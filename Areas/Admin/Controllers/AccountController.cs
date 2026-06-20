using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Repositories.Interfaces;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
public class AccountController : Controller
{
    private readonly IUserRepository _userRepository;

    public AccountController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        // DB validation check with hard-coded backup override
        bool isValid = false;
        
        try
        {
            var user = await _userRepository.GetByEmailAsync(username);
            if (user == null)
            {
                // check username instead
                user = await _userRepository.ValidateUserAsync(username, password);
            }
            
            if (user != null && user.Role == "Admin")
            {
                isValid = true;
            }
        }
        catch
        {
            // Database offline: fall back
        }

        // Hard-coded admin fallback override checks (for offline demo)
        if (!isValid && 
            ((username == "admin_seyara" && password == "AdminPass123Hash") || 
             (username == "admin" && password == "admin") ||
             (username == "admin@seyara.com" && password == "AdminPass123")))
        {
            isValid = true;
        }

        if (isValid)
        {
            HttpContext.Session.SetString("AdminUser", username);
            return RedirectToAction("Index", "Dashboard");
        }

        ModelState.AddModelError("", "Invalid administrative credentials.");
        return View();
    }

    [HttpGet]
    [HttpPost]
    public IActionResult Logout()
    {
        HttpContext.Session.Remove("AdminUser");
        return RedirectToAction(nameof(Login));
    }
}
