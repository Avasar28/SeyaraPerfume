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

public class CheckoutController : Controller
{
    private readonly ICartRepository _cartRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IUserRepository _userRepository;

    public CheckoutController(ICartRepository cartRepository, IOrderRepository orderRepository, IUserRepository userRepository)
    {
        _cartRepository = cartRepository;
        _orderRepository = orderRepository;
        _userRepository = userRepository;
    }

    private List<CartItem> GetSessionCart()
    {
        var cartJson = HttpContext.Session.GetString("GuestCart");
        if (string.IsNullOrEmpty(cartJson)) return new List<CartItem>();
        try
        {
            var list = System.Text.Json.JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
            foreach (var item in list)
            {
                if (item.Product == null)
                {
                    item.Product = GetMockProduct(item.ProductId, item.SelectedVolume);
                }
            }
            return list;
        }
        catch
        {
            return new List<CartItem>();
        }
    }

    private AddressViewModel GetSessionAddress()
    {
        var addressJson = HttpContext.Session.GetString("CustomerAddress");
        if (string.IsNullOrEmpty(addressJson)) return new AddressViewModel();
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<AddressViewModel>(addressJson) ?? new AddressViewModel();
        }
        catch
        {
            return new AddressViewModel();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
        }

        IEnumerable<CartItem> items = await _cartRepository.GetByUserIdAsync(customerId.Value);

        if (items == null || !items.Any())
        {
            return RedirectToAction("Index", "Cart");
        }

        decimal subtotal = items.Sum(i => (i.Product?.Price ?? 0) * i.Quantity);
        decimal discount = 0;
        string? activeCoupon = HttpContext.Session.GetString("ActiveCoupon");

        if (!string.IsNullOrEmpty(activeCoupon))
        {
            if (activeCoupon.Equals("SEYARA10", StringComparison.OrdinalIgnoreCase))
            {
                discount = subtotal * 0.10m;
            }
            else if (activeCoupon.Equals("WELCOME150", StringComparison.OrdinalIgnoreCase) && subtotal >= 1500)
            {
                discount = 150.00m;
            }
        }

        decimal shipping = subtotal > 1000 ? 0 : 100.00m;
        decimal grandTotal = Math.Max(0, subtotal - discount + shipping);

        var model = new CheckoutViewModel
        {
            CartItems = items,
            SubTotal = subtotal,
            CouponDiscount = discount,
            ShippingCharge = shipping,
            TotalAmount = grandTotal,
            CouponCode = activeCoupon,
            Email = HttpContext.Session.GetString("CustomerEmail") ?? string.Empty,
            Phone = string.Empty,
            ShippingAddress = GetSessionAddress()
        };

        if (string.IsNullOrEmpty(model.Email))
        {
            var user = await _userRepository.GetByIdAsync(customerId.Value);
            if (user != null)
            {
                model.Email = user.Email;
                model.Phone = user.Phone;
                model.ShippingAddress.FirstName = user.FirstName;
                model.ShippingAddress.LastName = user.LastName;
                model.ShippingAddress.Phone = user.Phone;
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
        }

        IEnumerable<CartItem> items = await _cartRepository.GetByUserIdAsync(customerId.Value);

        if (items == null || !items.Any())
        {
            TempData["CheckoutError"] = "Your shopping bag is empty.";
            return RedirectToAction("Index", "Cart");
        }

        // Re-calculate pricing totals to prevent tampering
        decimal subtotal = items.Sum(i => (i.Product?.Price ?? 0) * i.Quantity);
        decimal discount = 0;
        string? activeCoupon = HttpContext.Session.GetString("ActiveCoupon");

        if (!string.IsNullOrEmpty(activeCoupon))
        {
            if (activeCoupon.Equals("SEYARA10", StringComparison.OrdinalIgnoreCase))
            {
                discount = subtotal * 0.10m;
            }
            else if (activeCoupon.Equals("WELCOME150", StringComparison.OrdinalIgnoreCase) && subtotal >= 1500)
            {
                discount = 150.00m;
            }
        }

        decimal shipping = subtotal > 1000 ? 0 : 100.00m;
        decimal grandTotal = Math.Max(0, subtotal - discount + shipping);

        // Address synchronization and dynamic validation handling
        if (model.SameAsShipping)
        {
            // Sync billing address from shipping address
            model.BillingAddress.FirstName = model.ShippingAddress.FirstName;
            model.BillingAddress.LastName = model.ShippingAddress.LastName;
            model.BillingAddress.AddressLine1 = model.ShippingAddress.AddressLine1;
            model.BillingAddress.AddressLine2 = model.ShippingAddress.AddressLine2;
            model.BillingAddress.City = model.ShippingAddress.City;
            model.BillingAddress.State = model.ShippingAddress.State;
            model.BillingAddress.PostalCode = model.ShippingAddress.PostalCode;
            model.BillingAddress.Country = model.ShippingAddress.Country;
            model.BillingAddress.Phone = model.ShippingAddress.Phone;

            // Remove BillingAddress model validation errors to prevent silent block
            foreach (var key in ModelState.Keys.Where(k => k.StartsWith("BillingAddress.")).ToList())
            {
                ModelState.Remove(key);
            }
        }
        else
        {
            // Country and Phone are not inputs in the billing address form, so copy them from shipping
            model.BillingAddress.Country = model.ShippingAddress.Country;
            model.BillingAddress.Phone = model.ShippingAddress.Phone;
            ModelState.Remove("BillingAddress.Country");
            ModelState.Remove("BillingAddress.Phone");
        }

        // Enforce validations
        if (!ModelState.IsValid)
        {
            model.CartItems = items;
            model.SubTotal = subtotal;
            model.CouponDiscount = discount;
            model.ShippingCharge = shipping;
            model.TotalAmount = grandTotal;
            model.CouponCode = activeCoupon;
            return View("Index", model);
        }

        try
        {
            // Format addresses
            var addr = model.ShippingAddress;
            string formattedShipping = $"{addr.AddressLine1}, {(string.IsNullOrEmpty(addr.AddressLine2) ? "" : addr.AddressLine2 + ", ")}{addr.City}, {addr.State} - {addr.PostalCode}";
            string city = addr.City;
            string postalCode = addr.PostalCode;
            string country = addr.Country;

            var order = new Order
            {
                UserId = customerId.Value,
                OrderNumber = string.Empty, // Let database generate sequential order number
                OrderDate = DateTime.UtcNow,
                SubTotal = subtotal,
                CouponDiscount = discount,
                ShippingCharge = shipping,
                TotalAmount = grandTotal,
                Status = "Confirmed", // Initial state
                PaymentStatus = model.PaymentMethod == "Razorpay" ? "Paid" : "Pending", // Razorpay resolves instantly in simulator
                PaymentMethod = model.PaymentMethod,
                ShippingAddress = formattedShipping,
                City = city,
                PostalCode = postalCode,
                Country = country
            };

            // Bind items
            foreach (var item in items)
            {
                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Product?.Price ?? 999.00m,
                    SelectedVolume = item.SelectedVolume
                });
            }

            var success = await _orderRepository.CreateOrderAsync(order);
            if (success)
            {
                // Note: database cart is already cleared inside CreateOrderAsync transaction,
                // but we also clear active coupon in session
                HttpContext.Session.Remove("ActiveCoupon");
                return RedirectToAction(nameof(Confirmation), new { orderId = order.Id });
            }

            TempData["CheckoutError"] = "Something went wrong while processing your order. Please try again.";
        }
        catch (Exception ex)
        {
            // Catch database key violations or other stored procedure failures and show them
            TempData["CheckoutError"] = $"Order processing failed: {ex.InnerException?.Message ?? ex.Message}";
        }

        model.CartItems = items;
        model.SubTotal = subtotal;
        model.CouponDiscount = discount;
        model.ShippingCharge = shipping;
        model.TotalAmount = grandTotal;
        model.CouponCode = activeCoupon;
        return View("Index", model);
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            return NotFound();
        }
        return View(order);
    }



    private static Product GetMockProduct(int id, string size)
    {
        string name = id switch
        {
            1 => "Seyara Azure Oud",
            2 => "Seyara Santal Breeze",
            3 => "Seyara Rose Nectar",
            4 => "Seyara Saffron Dusk",
            5 => "Seyara Citrus Bloom",
            _ => "Seyara Signature Scent"
        };
        decimal price = id switch
        {
            1 => size == "100ml" ? 1999.00m : 1199.00m,
            2 => size == "100ml" ? 1799.00m : 1099.00m,
            3 => size == "100ml" ? 1599.00m : 999.00m,
            4 => size == "100ml" ? 2199.00m : 1299.00m,
            5 => size == "100ml" ? 1399.00m : 899.00m,
            _ => 999.00m
        };
        string img = id switch
        {
            1 => "/images/products/azure-oud-1.jpg",
            2 => "/images/products/santal-breeze-1.jpg",
            3 => "/images/products/rose-nectar-1.jpg",
            4 => "/images/products/saffron-dusk-1.jpg",
            5 => "/images/products/citrus-bloom-1.jpg",
            _ => "/images/products/placeholder.jpg"
        };
        return new Product
        {
            Id = id,
            Name = name,
            Price = price,
            ImageUrl = img,
            Volume = size
        };
    }
}
