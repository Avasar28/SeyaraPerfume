using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using SeyaraPerfume.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrderController : Controller
{
    private readonly IOrderRepository _orderRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly string _connectionString;

    public OrderController(IOrderRepository orderRepository, IUserRepository userRepository, IEmailService emailService, IConfiguration configuration)
    {
        _orderRepository = orderRepository;
        _userRepository = userRepository;
        _emailService = emailService;
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await _orderRepository.GetAllOrdersAsync();
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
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
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
            {
                TempData["OrderError"] = "Order not found.";
                return RedirectToAction(nameof(Details), new { id = id });
            }

            if (order.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                TempData["OrderError"] = "Cancelled orders cannot be reopened.";
                return RedirectToAction(nameof(Details), new { id = id });
            }

            var success = await _orderRepository.UpdateOrderStatusAsync(id, status);
            if (success)
            {
                TempData["OrderSuccess"] = $"Order status updated to '{status}' successfully!";
                
                try
                {
                    if (status.Equals("Shipped", StringComparison.OrdinalIgnoreCase) || status.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
                    {
                        var updatedOrder = await _orderRepository.GetByIdAsync(id);
                        if (updatedOrder != null)
                        {
                            var user = await _userRepository.GetByIdAsync(updatedOrder.UserId);
                            if (user != null)
                            {
                                var customerName = $"{user.FirstName} {user.LastName}";
                                if (status.Equals("Shipped", StringComparison.OrdinalIgnoreCase))
                                {
                                    await _emailService.SendOrderShippedEmailAsync(user.Email, customerName, updatedOrder.OrderNumber, updatedOrder.ShippingMethod ?? "Standard Courier", updatedOrder.TrackingNumber ?? "N/A");
                                }
                                else if (status.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
                                {
                                    await _emailService.SendOrderDeliveredEmailAsync(user.Email, customerName, updatedOrder.OrderNumber);
                                }
                            }
                        }
                    }
                }
                catch (Exception emailEx)
                {
                    Console.WriteLine($"Failed to send order status update email: {emailEx.Message}");
                }
            }
            else
            {
                TempData["OrderError"] = "Failed to update order status.";
            }
        }
        catch (Exception ex)
        {
            TempData["OrderError"] = $"Failed to update order status: {ex.Message}";
        }

        return RedirectToAction(nameof(Details), new { id = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePaymentStatus(int id, string paymentStatus)
    {
        try
        {
            var success = await _orderRepository.UpdatePaymentStatusAsync(id, paymentStatus);
            if (success)
            {
                TempData["OrderSuccess"] = $"Payment status updated to '{paymentStatus}' successfully!";
            }
            else
            {
                TempData["OrderError"] = "Failed to update payment status.";
            }
        }
        catch (Exception ex)
        {
            TempData["OrderError"] = $"Failed to update payment status: {ex.Message}";
        }

        return RedirectToAction(nameof(Details), new { id = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTracking(int id, string? shippingMethod, string? trackingNumber)
    {
        try
        {
            var success = await _orderRepository.UpdateTrackingAsync(id, shippingMethod, trackingNumber);
            if (success)
            {
                TempData["OrderSuccess"] = "Shipping carrier and tracking details updated successfully!";
            }
            else
            {
                TempData["OrderError"] = "Failed to update tracking details.";
            }
        }
        catch (Exception ex)
        {
            TempData["OrderError"] = $"Failed to update tracking: {ex.Message}";
        }

        return RedirectToAction(nameof(Details), new { id = id });
    }
}
