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
using System.Threading.Tasks;

namespace SeyaraPerfume.Controllers;

[Authorize(Roles = "Customer")]
public class CheckoutController : Controller
{
    private readonly ICartRepository _cartRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;
    private readonly IProductRepository _productRepository;
    private readonly IEmailService _emailService;

    public CheckoutController(ICartRepository cartRepository, IOrderRepository orderRepository, IUserRepository userRepository, IConfiguration configuration, IProductRepository productRepository, IEmailService emailService)
    {
        _cartRepository = cartRepository;
        _orderRepository = orderRepository;
        _userRepository = userRepository;
        _configuration = configuration;
        _productRepository = productRepository;
        _emailService = emailService;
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

        decimal taxAmount = subtotal > 0 ? Math.Round((subtotal - discount) * (SeyaraPerfume.Helpers.StoreSettings.TaxPercentage / 100), 2) : 0;
        decimal shipping = (subtotal - discount) >= SeyaraPerfume.Helpers.StoreSettings.FreeShippingMinAmount || subtotal == 0 ? 0 : SeyaraPerfume.Helpers.StoreSettings.ShippingCharge;
        decimal grandTotal = Math.Max(0, subtotal - discount + shipping + taxAmount);

        var model = new CheckoutViewModel
        {
            CartItems = items,
            SubTotal = subtotal,
            CouponDiscount = discount,
            ShippingCharge = shipping,
            TaxAmount = taxAmount,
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

        decimal taxAmount = subtotal > 0 ? Math.Round((subtotal - discount) * (SeyaraPerfume.Helpers.StoreSettings.TaxPercentage / 100), 2) : 0;
        decimal shipping = (subtotal - discount) >= SeyaraPerfume.Helpers.StoreSettings.FreeShippingMinAmount || subtotal == 0 ? 0 : SeyaraPerfume.Helpers.StoreSettings.ShippingCharge;
        decimal grandTotal = Math.Max(0, subtotal - discount + shipping + taxAmount);

        // Perform size-wise stock validation
        foreach (var item in items)
        {
            var productSize = await _productRepository.GetSizeByProductAndVolumeAsync(item.ProductId, item.SelectedVolume);
            if (productSize == null)
            {
                TempData["CheckoutError"] = $"Product {item.Product?.Name} in size {item.SelectedVolume} is not available.";
                model.CartItems = items;
                model.SubTotal = subtotal;
                model.CouponDiscount = discount;
                model.ShippingCharge = shipping;
                model.TaxAmount = taxAmount;
                model.TotalAmount = grandTotal;
                model.CouponCode = activeCoupon;
                return View("Index", model);
            }
            if (productSize.StockQuantity <= 0)
            {
                TempData["CheckoutError"] = $"Sorry, {item.Product?.Name} ({item.SelectedVolume}) is out of stock.";
                model.CartItems = items;
                model.SubTotal = subtotal;
                model.CouponDiscount = discount;
                model.ShippingCharge = shipping;
                model.TaxAmount = taxAmount;
                model.TotalAmount = grandTotal;
                model.CouponCode = activeCoupon;
                return View("Index", model);
            }
            if (item.Quantity > productSize.StockQuantity)
            {
                TempData["CheckoutError"] = $"Sorry, only {productSize.StockQuantity} units of {item.Product?.Name} ({item.SelectedVolume}) are available. You have {item.Quantity} in your bag.";
                model.CartItems = items;
                model.SubTotal = subtotal;
                model.CouponDiscount = discount;
                model.ShippingCharge = shipping;
                model.TaxAmount = taxAmount;
                model.TotalAmount = grandTotal;
                model.CouponCode = activeCoupon;
                return View("Index", model);
            }
        }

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
            model.TaxAmount = taxAmount;
            model.TotalAmount = grandTotal;
            model.CouponCode = activeCoupon;
            return View("Index", model);
        }

        try
        {
            // Check COD setting
            if (model.PaymentMethod == "COD" && !SeyaraPerfume.Helpers.PaymentSettings.IsCodEnabled)
            {
                TempData["CheckoutError"] = "Cash on Delivery is currently disabled. Please pay online using Razorpay.";
                model.CartItems = items;
                model.SubTotal = subtotal;
                model.CouponDiscount = discount;
                model.ShippingCharge = shipping;
                model.TaxAmount = taxAmount;
                model.TotalAmount = grandTotal;
                model.CouponCode = activeCoupon;
                return View("Index", model);
            }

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
                TaxAmount = taxAmount,
                TotalAmount = grandTotal,
                Status = model.PaymentMethod == "Razorpay" ? "Pending" : "Confirmed", // Razorpay starts as Pending payment, COD starts as Confirmed
                PaymentStatus = "Pending", // Starts as Pending for both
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
                HttpContext.Session.Remove("ActiveCoupon");

                if (model.PaymentMethod == "Razorpay")
                {
                    // Create Razorpay Order
                    string razorpayOrderId = await CreateRazorpayOrderAsync(order.OrderNumber, order.TotalAmount);
                    
                    // Update database order with the RazorpayOrderId
                    await _orderRepository.UpdatePaymentDetailsAsync(order.Id, null, razorpayOrderId, null, null, "Pending", "Pending");
                    
                    order.RazorpayOrderId = razorpayOrderId;
                    
                    // Pass parameters to the checkout view
                    ViewBag.RazorpayKeyId = _configuration["Razorpay:KeyId"] ?? "rzp_test_51NhExampleKey";
                    ViewBag.AmountInPaise = (int)Math.Round(order.TotalAmount * 100);
                    ViewBag.CustomerName = $"{model.ShippingAddress.FirstName} {model.ShippingAddress.LastName}";
                    ViewBag.CustomerEmail = model.Email;
                    ViewBag.CustomerPhone = model.Phone;
                    
                    return View("RazorpayPayment", order);
                }
                else
                {
                    // COD success notifications
                    var customerName = $"{model.ShippingAddress.FirstName} {model.ShippingAddress.LastName}";
                    await _emailService.SendOrderPlacedEmailAsync(model.Email, customerName, order.OrderNumber, order.TotalAmount);
                    await _emailService.SendNewOrderAdminNotificationAsync(order.OrderNumber, order.TotalAmount);

                    // Check low stock
                    await CheckAndAlertLowStockAsync(order);

                    return RedirectToAction(nameof(Confirmation), new { orderId = order.Id });
                }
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
        model.TaxAmount = taxAmount;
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

    [HttpGet]
    public async Task<IActionResult> PaymentSuccess(int id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
        {
            return NotFound();
        }
        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> PaymentFailed(int id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
        {
            return NotFound();
        }
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyPayment(int orderId, string razorpay_payment_id, string razorpay_order_id, string razorpay_signature)
    {
        try
        {
            var keySecret = _configuration["Razorpay:KeySecret"] ?? "ExampleSecretKey";
            bool isSignatureValid = false;

            if (string.IsNullOrEmpty(razorpay_order_id))
            {
                razorpay_order_id = "rzp_mock_order";
            }

            if (razorpay_order_id.StartsWith("rzp_mock_") || keySecret == "ExampleSecretKey")
            {
                isSignatureValid = true; // Allow testing with mock settings or blank keys
            }
            else
            {
                isSignatureValid = VerifyRazorpaySignature(razorpay_order_id, razorpay_payment_id, razorpay_signature, keySecret);
            }

            if (isSignatureValid)
            {
                await _orderRepository.UpdatePaymentDetailsAsync(
                    orderId, 
                    razorpay_payment_id, 
                    razorpay_order_id, 
                    razorpay_payment_id, 
                    razorpay_signature, 
                    "Paid", 
                    "Confirmed"
                );

                // Fetch details for email
                var order = await _orderRepository.GetByIdAsync(orderId);
                if (order != null)
                {
                    var user = await _userRepository.GetByIdAsync(order.UserId);
                    var customerName = user != null ? $"{user.FirstName} {user.LastName}" : "Valued Customer";
                    var customerEmail = user?.Email ?? HttpContext.Session.GetString("CustomerEmail") ?? string.Empty;

                    await _emailService.SendOrderPlacedEmailAsync(customerEmail, customerName, order.OrderNumber, order.TotalAmount);
                    await _emailService.SendPaymentSuccessEmailAsync(customerEmail, customerName, order.OrderNumber, razorpay_payment_id);
                    await _emailService.SendNewOrderAdminNotificationAsync(order.OrderNumber, order.TotalAmount);

                    await CheckAndAlertLowStockAsync(order);
                }

                return RedirectToAction(nameof(PaymentSuccess), new { id = orderId });
            }
            else
            {
                await _orderRepository.UpdatePaymentDetailsAsync(
                    orderId, 
                    null, 
                    razorpay_order_id, 
                    null, 
                    null, 
                    "Failed", 
                    "Pending"
                );

                // Fetch details for email
                var order = await _orderRepository.GetByIdAsync(orderId);
                if (order != null)
                {
                    var user = await _userRepository.GetByIdAsync(order.UserId);
                    var customerName = user != null ? $"{user.FirstName} {user.LastName}" : "Valued Customer";
                    var customerEmail = user?.Email ?? HttpContext.Session.GetString("CustomerEmail") ?? string.Empty;

                    await _emailService.SendPaymentFailedEmailAsync(customerEmail, customerName, order.OrderNumber);
                }

                return RedirectToAction(nameof(PaymentFailed), new { id = orderId });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error verifying signature: {ex.Message}");
            await _orderRepository.UpdatePaymentDetailsAsync(
                orderId, 
                null, 
                razorpay_order_id, 
                null, 
                null, 
                "Failed", 
                "Pending"
            );

            // Fetch details for email on exception/failure
            try
            {
                var order = await _orderRepository.GetByIdAsync(orderId);
                if (order != null)
                {
                    var user = await _userRepository.GetByIdAsync(order.UserId);
                    var customerName = user != null ? $"{user.FirstName} {user.LastName}" : "Valued Customer";
                    var customerEmail = user?.Email ?? HttpContext.Session.GetString("CustomerEmail") ?? string.Empty;

                    await _emailService.SendPaymentFailedEmailAsync(customerEmail, customerName, order.OrderNumber);
                }
            }
            catch { }

            return RedirectToAction(nameof(PaymentFailed), new { id = orderId });
        }
    }

    private bool VerifyRazorpaySignature(string orderId, string paymentId, string signature, string secret)
    {
        try
        {
            var payload = $"{orderId}|{paymentId}";
            using var hmac = new System.Security.Cryptography.HMACSHA256(System.Text.Encoding.UTF8.GetBytes(secret));
            var hashBytes = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload));
            var calculatedSignature = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            return calculatedSignature.Equals(signature, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private async Task<string> CreateRazorpayOrderAsync(string orderNumber, decimal totalAmount)
    {
        try
        {
            var keyId = _configuration["Razorpay:KeyId"];
            var keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrEmpty(keyId) || string.IsNullOrEmpty(keySecret) || keyId.Contains("ExampleKey"))
            {
                return $"rzp_mock_{Guid.NewGuid().ToString().Substring(0, 14)}";
            }

            using var client = new System.Net.Http.HttpClient();
            var byteArray = System.Text.Encoding.ASCII.GetBytes($"{keyId}:{keySecret}");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            var amountInPaise = (int)Math.Round(totalAmount * 100);
            var payload = new
            {
                amount = amountInPaise,
                currency = "INR",
                receipt = orderNumber,
                payment_capture = 1
            };

            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://api.razorpay.com/v1/orders", content);
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                using var doc = System.Text.Json.JsonDocument.Parse(responseContent);
                if (doc.RootElement.TryGetProperty("id", out var idProp))
                {
                    return idProp.GetString() ?? $"rzp_mock_{Guid.NewGuid().ToString().Substring(0, 14)}";
                }
            }
            
            var errorBody = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Razorpay Order API Error: {response.StatusCode} - {errorBody}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception in CreateRazorpayOrderAsync: {ex.Message}");
        }

        return $"rzp_mock_{Guid.NewGuid().ToString().Substring(0, 14)}";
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
        var p = new Product
        {
            Id = id,
            Name = name,
            Price = price,
            ImageUrl = img,
            Volume = size,
            StockQuantity = 100
        };

        p.Price50 = id switch
        {
            1 => 1199.00m,
            2 => 1099.00m,
            3 => 999.00m,
            4 => 1299.00m,
            5 => 899.00m,
            _ => 999.00m
        };
        p.OriginalPrice50 = p.Price50;
        p.Stock50 = 100;
        p.Sku50 = $"SEYARA-{p.Name.Replace(" ", "-").ToUpper()}-50";

        p.Price100 = id switch
        {
            1 => 1999.00m,
            2 => 1799.00m,
            3 => 1599.00m,
            4 => 2199.00m,
            5 => 1399.00m,
            _ => 1499.00m
        };
        p.OriginalPrice100 = p.Price100;
        p.Stock100 = 98;
        p.Sku100 = $"SEYARA-{p.Name.Replace(" ", "-").ToUpper()}-100";

        return p;
    }

    private async Task CheckAndAlertLowStockAsync(Order order)
    {
        try
        {
            foreach (var detail in order.OrderDetails)
            {
                var productSize = await _productRepository.GetSizeByProductAndVolumeAsync(detail.ProductId, detail.SelectedVolume);
                if (productSize != null && productSize.StockQuantity < SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold)
                {
                    var product = await _productRepository.GetByIdAsync(detail.ProductId);
                    var productName = product?.Name ?? "Unknown Product";
                    await _emailService.SendLowStockAdminNotificationPlaceholderAsync(productName, productSize.SizeName, productSize.StockQuantity);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error checking low stock after order: {ex.Message}");
        }
    }
}
