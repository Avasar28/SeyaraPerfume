using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using SeyaraPerfume.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Controllers;

public class AccountController : Controller
{
    private readonly IUserRepository _userRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IOrderRepository _orderRepository;

    public AccountController(IUserRepository userRepository, ICartRepository cartRepository, IOrderRepository orderRepository)
    {
        _userRepository = userRepository;
        _cartRepository = cartRepository;
        _orderRepository = orderRepository;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        if (ModelState.IsValid)
        {
            var user = await _userRepository.ValidateUserAsync(model.Email, model.Password);
            if (user != null)
            {
                HttpContext.Session.SetInt32("CustomerId", user.Id);
                HttpContext.Session.SetString("CustomerName", user.FirstName);
                HttpContext.Session.SetString("CustomerEmail", user.Email);

                // Merge session-based guest cart items
                await MergeSessionCartToDatabase(user.Id);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }
            ModelState.AddModelError("", "Invalid email or password.");
        }
        ViewBag.ReturnUrl = returnUrl;
        return View(model);
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            var existingUser = await _userRepository.GetByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Email is already registered.");
                return View(model);
            }

            var user = new User
            {
                Email = model.Email,
                PasswordHash = model.Password, // basic plain text simulation
                FirstName = model.FirstName,
                LastName = model.LastName,
                Phone = model.Phone,
                Role = "Customer",
                CreatedAt = DateTime.UtcNow
            };

            var registered = await _userRepository.RegisterAsync(user);
            if (registered)
            {
                var registeredUser = await _userRepository.GetByEmailAsync(model.Email);
                if (registeredUser != null)
                {
                    HttpContext.Session.SetInt32("CustomerId", registeredUser.Id);
                    HttpContext.Session.SetString("CustomerName", registeredUser.FirstName);
                    HttpContext.Session.SetString("CustomerEmail", registeredUser.Email);
                    await MergeSessionCartToDatabase(registeredUser.Id);
                }
                return RedirectToAction("Index", "Home");
            }
            ModelState.AddModelError("", "Registration failed. Try again.");
        }
        return View(model);
    }

    [HttpGet]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public IActionResult LogoutPost()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction(nameof(Login));
        }

        var user = await _userRepository.GetByIdAsync(customerId.Value);
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        var address = GetSessionAddress();
        ViewBag.Address = address;

        return View(user);
    }

    [HttpPost]
    public IActionResult UpdateAddress(AddressViewModel model)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction(nameof(Login));
        }

        if (ModelState.IsValid)
        {
            SaveSessionAddress(model);
            TempData["ProfileSuccess"] = "Address updated successfully!";
        }
        else
        {
            TempData["ProfileError"] = "Failed to update address. Please check input details.";
        }
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Orders()
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction(nameof(Login));
        }

        var orders = await _orderRepository.GetByUserIdAsync(customerId.Value);
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetail(int id)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction(nameof(Login));
        }

        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null || order.UserId != customerId.Value)
        {
            return NotFound();
        }

        return View(order);
    }

    private async Task MergeSessionCartToDatabase(int customerId)
    {
        var cartJson = HttpContext.Session.GetString("GuestCart");
        if (string.IsNullOrEmpty(cartJson)) return;
        try
        {
            var sessionCart = System.Text.Json.JsonSerializer.Deserialize<List<CartItem>>(cartJson);
            if (sessionCart != null && sessionCart.Any())
            {
                foreach (var item in sessionCart)
                {
                    var cartItem = new CartItem
                    {
                        UserId = customerId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        SelectedVolume = item.SelectedVolume,
                        AddedAt = item.AddedAt
                    };
                    await _cartRepository.AddItemAsync(cartItem);
                }
                HttpContext.Session.Remove("GuestCart");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Failed to merge guest session cart: " + ex.Message);
        }
    }

    private AddressViewModel GetSessionAddress()
    {
        var addressJson = HttpContext.Session.GetString("CustomerAddress");
        if (string.IsNullOrEmpty(addressJson))
        {
            return new AddressViewModel
            {
                FirstName = HttpContext.Session.GetString("CustomerName") ?? "Avsar",
                LastName = "Seyara",
                AddressLine1 = "123 Elegance Boulevard",
                City = "Mumbai",
                State = "Maharashtra",
                PostalCode = "400001",
                Country = "India",
                Phone = "+91 99999 88888"
            };
        }
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<AddressViewModel>(addressJson) ?? new AddressViewModel();
        }
        catch
        {
            return new AddressViewModel();
        }
    }

    private void SaveSessionAddress(AddressViewModel address)
    {
        HttpContext.Session.SetString("CustomerAddress", System.Text.Json.JsonSerializer.Serialize(address));
    }
}
