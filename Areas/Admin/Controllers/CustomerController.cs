using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Repositories.Interfaces;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
public class CustomerController : Controller
{
    private readonly IUserRepository _userRepository;

    public CustomerController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminUser")))
        {
            return RedirectToAction("Login", "Account");
        }

        var customers = await _userRepository.GetAllCustomersAsync();
        return View(customers);
    }
}
