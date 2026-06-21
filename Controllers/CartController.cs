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

public class CartController : Controller
{
    private readonly ICartRepository _cartRepository;

    public CartController(ICartRepository cartRepository)
    {
        _cartRepository = cartRepository;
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

    private void SaveSessionCart(List<CartItem> cart)
    {
        HttpContext.Session.SetString("GuestCart", System.Text.Json.JsonSerializer.Serialize(cart));
    }

    private async Task UpdateCartCountSession(int? customerId)
    {
        int count = 0;
        if (customerId.HasValue)
        {
            var items = await _cartRepository.GetByUserIdAsync(customerId.Value);
            count = items.Sum(i => i.Quantity);
        }
        else
        {
            count = GetSessionCart().Sum(i => i.Quantity);
        }
        HttpContext.Session.SetInt32("CartCount", count);
    }

    public async Task<IActionResult> Index()
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        IEnumerable<CartItem> items;

        if (customerId.HasValue)
        {
            items = await _cartRepository.GetByUserIdAsync(customerId.Value);
        }
        else
        {
            items = GetSessionCart();
        }

        // Coupon application
        decimal discount = 0;
        string? activeCoupon = HttpContext.Session.GetString("ActiveCoupon");
        decimal subtotal = items.Sum(i => (i.Product?.Price ?? 0) * i.Quantity);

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

        decimal taxAmount = subtotal > 0 ? Math.Round((subtotal - discount) * (SeyaraPerfume.Helpers.StoreSettings.TaxPercentage / 100), 2) : 0;
        decimal shipping = (subtotal - discount) >= SeyaraPerfume.Helpers.StoreSettings.FreeShippingMinAmount || subtotal == 0 ? 0 : SeyaraPerfume.Helpers.StoreSettings.ShippingCharge;
        decimal grandTotal = Math.Max(0, subtotal - discount + shipping + taxAmount);

        var viewModel = new CartViewModel
        {
            Items = items,
            TotalAmount = grandTotal,
            TaxAmount = taxAmount
        };

        ViewBag.SubTotal = subtotal;
        ViewBag.CouponDiscount = discount;
        ViewBag.ShippingCharge = shipping;
        ViewBag.TaxAmount = taxAmount;
        ViewBag.TaxPercentage = SeyaraPerfume.Helpers.StoreSettings.TaxPercentage;
        ViewBag.ActiveCoupon = activeCoupon;

        await UpdateCartCountSession(customerId);

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int productId, int quantity, string selectedVolume)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId.HasValue)
        {
            var cartItem = new CartItem
            {
                UserId = customerId.Value,
                ProductId = productId,
                Quantity = quantity,
                SelectedVolume = selectedVolume,
                AddedAt = DateTime.UtcNow
            };
            await _cartRepository.AddItemAsync(cartItem);
        }
        else
        {
            var cart = GetSessionCart();
            var existing = cart.FirstOrDefault(i => i.ProductId == productId && i.SelectedVolume == selectedVolume);
            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                var item = new CartItem
                {
                    Id = cart.Count + 1,
                    ProductId = productId,
                    Quantity = quantity,
                    SelectedVolume = selectedVolume,
                    AddedAt = DateTime.UtcNow
                };
                cart.Add(item);
            }
            SaveSessionCart(cart);
        }

        await UpdateCartCountSession(customerId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId.HasValue)
        {
            await _cartRepository.UpdateQuantityAsync(cartItemId, quantity);
        }
        else
        {
            var cart = GetSessionCart();
            var existing = cart.FirstOrDefault(i => i.Id == cartItemId);
            if (existing != null)
            {
                existing.Quantity = quantity;
                SaveSessionCart(cart);
            }
        }

        await UpdateCartCountSession(customerId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId.HasValue)
        {
            await _cartRepository.RemoveItemAsync(cartItemId);
        }
        else
        {
            var cart = GetSessionCart();
            var existing = cart.FirstOrDefault(i => i.Id == cartItemId);
            if (existing != null)
            {
                cart.Remove(existing);
                SaveSessionCart(cart);
            }
        }

        await UpdateCartCountSession(customerId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult ApplyCoupon(string couponCode)
    {
        if (string.IsNullOrWhiteSpace(couponCode))
        {
            HttpContext.Session.Remove("ActiveCoupon");
            TempData["CouponError"] = "Coupon code cannot be empty.";
        }
        else if (couponCode.Equals("SEYARA10", StringComparison.OrdinalIgnoreCase) || 
                 couponCode.Equals("WELCOME150", StringComparison.OrdinalIgnoreCase))
        {
            HttpContext.Session.SetString("ActiveCoupon", couponCode.ToUpper());
            TempData["CouponSuccess"] = $"Coupon '{couponCode.ToUpper()}' applied successfully!";
        }
        else
        {
            HttpContext.Session.Remove("ActiveCoupon");
            TempData["CouponError"] = "Invalid coupon code.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult RemoveCoupon()
    {
        HttpContext.Session.Remove("ActiveCoupon");
        TempData["CouponSuccess"] = "Coupon removed.";
        return RedirectToAction(nameof(Index));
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
