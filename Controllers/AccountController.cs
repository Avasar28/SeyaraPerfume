using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using SeyaraPerfume.ViewModels;
using SeyaraPerfume.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SeyaraPerfume.Controllers;

public class AccountController : Controller
{
    private readonly IUserRepository _userRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IEmailService _emailService;

    public AccountController(IUserRepository userRepository, ICartRepository cartRepository, IOrderRepository orderRepository, IEmailService emailService)
    {
        _userRepository = userRepository;
        _cartRepository = cartRepository;
        _orderRepository = orderRepository;
        _emailService = emailService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Customer"))
        {
            return RedirectToAction("Index", "Home");
        }
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        if (ModelState.IsValid)
        {
            var user = await _userRepository.ValidateUserAsync(model.Email, model.Password);
            if (user != null)
            {
                // Verify that user role matches Customer portal
                if (user.Role == "Customer")
                {
                    // Cookie Authentication sign in
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                        new Claim(ClaimTypes.Name, user.FirstName),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Role, "Customer")
                    };
                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var principal = new ClaimsPrincipal(identity);

                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = model.RememberMe,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                    };

                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

                    // Set compatibility Session keys
                    HttpContext.Session.SetInt32("CustomerId", user.Id);
                    HttpContext.Session.SetString("CustomerName", user.FirstName);
                    HttpContext.Session.SetString("CustomerEmail", user.Email);

                    // Merge guest session cart items
                    await MergeSessionCartToDatabase(user.Id);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    ModelState.AddModelError("", "Administrative users must sign in via the Management Portal.");
                    ViewBag.ReturnUrl = returnUrl;
                    return View(model);
                }
            }
            ModelState.AddModelError("", "Invalid email or password.");
        }
        ViewBag.ReturnUrl = returnUrl;
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Customer"))
        {
            return RedirectToAction("Index", "Home");
        }
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Email duplicate validation
            var existingEmail = await _userRepository.GetByEmailAsync(model.Email);
            if (existingEmail != null)
            {
                ModelState.AddModelError("Email", "Email is already registered.");
                return View(model);
            }

            // Phone duplicate validation
            if (!string.IsNullOrEmpty(model.Phone))
            {
                var existingPhone = await _userRepository.GetByPhoneAsync(model.Phone);
                if (existingPhone != null)
                {
                    ModelState.AddModelError("Phone", "Phone number is already registered.");
                    return View(model);
                }
            }

            var user = new User
            {
                Email = model.Email,
                PasswordHash = model.Password, // Hashed inside repository implementation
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
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, registeredUser.Id.ToString()),
                        new Claim(ClaimTypes.Name, registeredUser.FirstName),
                        new Claim(ClaimTypes.Email, registeredUser.Email),
                        new Claim(ClaimTypes.Role, "Customer")
                    };
                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var principal = new ClaimsPrincipal(identity);

                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                    HttpContext.Session.SetInt32("CustomerId", registeredUser.Id);
                    HttpContext.Session.SetString("CustomerName", registeredUser.FirstName);
                    HttpContext.Session.SetString("CustomerEmail", registeredUser.Email);
                    await MergeSessionCartToDatabase(registeredUser.Id);

                    // Trigger registration welcome email
                    await _emailService.SendWelcomeEmailAsync(registeredUser.Email, registeredUser.FirstName);
                }
                return RedirectToAction("Index", "Home");
            }
            ModelState.AddModelError("", "Registration failed. Try again.");
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> LogoutPost()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Profile()
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId") ?? 
                          (User.Identity?.IsAuthenticated == true ? Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier)) : null);
        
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
    [Authorize(Roles = "Customer")]
    public IActionResult UpdateAddress(AddressViewModel model)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId") ?? 
                          (User.Identity?.IsAuthenticated == true ? Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier)) : null);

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
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Orders()
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId") ?? 
                          (User.Identity?.IsAuthenticated == true ? Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier)) : null);

        if (!customerId.HasValue)
        {
            return RedirectToAction(nameof(Login));
        }

        var orders = await _orderRepository.GetByUserIdAsync(customerId.Value);
        return View(orders);
    }

    [HttpGet]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> OrderDetail(int id)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId") ?? 
                          (User.Identity?.IsAuthenticated == true ? Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier)) : null);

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

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            ModelState.AddModelError("", "Please provide your email address.");
            return View();
        }

        var user = await _userRepository.GetByEmailAsync(email);
        if (user != null && user.Role == "Customer")
        {
            // Trigger password reset email
            var resetLink = Url.Action("ResetPassword", "Account", new { token = Guid.NewGuid().ToString() }, Request.Scheme) 
                            ?? $"https://seyaraperfume.com/Account/ResetPassword?token={Guid.NewGuid()}";
            await _emailService.SendPasswordResetEmailPlaceholderAsync(user.Email, user.FirstName, resetLink);
            ViewBag.SuccessMessage = "A simulated password reset link has been dispatched to your email address.";
        }
        else
        {
            ViewBag.SuccessMessage = "If that email is registered in our system, a simulated reset link has been dispatched.";
        }
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? token)
    {
        ViewBag.Token = token ?? "demo-token";
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(string token, string email, string password, string confirmPassword)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
        {
            ModelState.AddModelError("", "All fields are required.");
            ViewBag.Token = token;
            return View();
        }

        if (password != confirmPassword)
        {
            ModelState.AddModelError("ConfirmPassword", "The password and confirmation password do not match.");
            ViewBag.Token = token;
            return View();
        }

        var user = await _userRepository.GetByEmailAsync(email);
        if (user != null && user.Role == "Customer")
        {
            var success = await _userRepository.ResetPasswordAsync(email, password);
            if (success)
            {
                ViewBag.SuccessMessage = "Password reset successful! You can now log in with your new password.";
            }
            else
            {
                ModelState.AddModelError("", "Failed to update the password. Please try again.");
            }
        }
        else
        {
            ModelState.AddModelError("Email", "Email address not found.");
        }


        ViewBag.Token = token;
        return View();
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
