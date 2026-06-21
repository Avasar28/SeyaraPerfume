using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Threading.Tasks;

namespace SeyaraPerfume.Controllers;

[Authorize(Roles = "Customer")]
public class OrderController : Controller
{
    private readonly IOrderRepository _orderRepository;

    public OrderController(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        int? customerId = HttpContext.Session.GetInt32("CustomerId");
        if (!customerId.HasValue)
        {
            return RedirectToAction("Login", "Account");
        }

        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null || order.UserId != customerId.Value)
        {
            return NotFound();
        }

        // Business rule: only allow cancelling if status is Pending or Confirmed
        if (order.Status == "Pending" || order.Status == "Confirmed")
        {
            try
            {
                var success = await _orderRepository.UpdateOrderStatusAsync(id, "Cancelled");
                if (success)
                {
                    TempData["OrderSuccess"] = "Your order has been cancelled successfully.";
                }
                else
                {
                    TempData["OrderError"] = "Failed to cancel the order.";
                }
            }
            catch (Exception ex)
            {
                TempData["OrderError"] = $"Failed to cancel order: {ex.Message}";
            }
        }
        else
        {
            TempData["OrderError"] = $"Order cannot be cancelled because it is already '{order.Status}'.";
        }

        return RedirectToAction("OrderDetail", "Account", new { id = id });
    }
}
