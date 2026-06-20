using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
public class OrderController : Controller
{
    private readonly IOrderRepository _orderRepository;
    private readonly string _connectionString;

    public OrderController(IOrderRepository orderRepository, IConfiguration configuration)
    {
        _orderRepository = orderRepository;
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminUser")))
        {
            return RedirectToAction("Login", "Account");
        }

        var orders = await _orderRepository.GetAllOrdersAsync();
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminUser")))
        {
            return RedirectToAction("Login", "Account");
        }

        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
        {
            return NotFound();
        }
        return View(order);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminUser")))
        {
            return RedirectToAction("Login", "Account");
        }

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
    public async Task<IActionResult> UpdatePaymentStatus(int id, string paymentStatus)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminUser")))
        {
            return RedirectToAction("Login", "Account");
        }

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
}
