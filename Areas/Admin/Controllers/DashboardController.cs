using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
public class DashboardController : Controller
{
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IUserRepository _userRepository;

    public DashboardController(IProductRepository productRepository, IOrderRepository orderRepository, IUserRepository userRepository)
    {
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _userRepository = userRepository;
    }

    public async Task<IActionResult> Index()
    {
        // Session security check
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminUser")))
        {
            return RedirectToAction("Login", "Account");
        }

        var products = await _productRepository.GetAllAsync();
        var orders = await _orderRepository.GetAllOrdersAsync();
        var users = await _userRepository.GetAllUsersAsync();

        ViewBag.ProductCount = products.Count();
        ViewBag.OrderCount = orders.Count();
        ViewBag.CustomerCount = users.Count(u => u.Role == "Customer");
        ViewBag.TotalRevenue = orders.Sum(o => o.TotalAmount);
        
        // Specific widgets metrics
        ViewBag.PendingOrdersCount = orders.Count(o => o.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase) || o.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase));
        
        // Low Stock checking (stock count < 20)
        var lowStock = products.Where(p => p.StockQuantity < 20).ToList();
        ViewBag.LowStockCount = lowStock.Count;
        ViewBag.LowStockProducts = lowStock.Take(5);

        // Recent Orders list
        ViewBag.RecentOrders = orders.OrderByDescending(o => o.OrderDate).Take(5);

        return View();
    }
}
