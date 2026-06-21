using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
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
        var products = await _productRepository.GetAllAsync();
        var orders = await _orderRepository.GetAllOrdersAsync();
        var users = await _userRepository.GetAllUsersAsync();

        ViewBag.ProductCount = products.Count();
        ViewBag.OrderCount = orders.Count();
        ViewBag.CustomerCount = users.Count(u => u.Role == "Customer");
        ViewBag.TotalRevenue = orders.Sum(o => o.TotalAmount);
        
        // Specific widgets metrics
        ViewBag.PendingOrdersCount = orders.Count(o => o.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase) || o.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase));
        
        // Low Stock checking (stock count < threshold) size-wise
        var threshold = SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold;
        var lowStockList = new List<Product>();
        foreach (var p in products)
        {
            if (p.Stock50 < threshold)
            {
                var copy = CloneProduct(p);
                copy.StockQuantity = p.Stock50;
                copy.Volume = "50ml";
                copy.ProductName = $"{p.Name} (50ml)";
                lowStockList.Add(copy);
            }
            if (p.Stock100 < threshold)
            {
                var copy = CloneProduct(p);
                copy.StockQuantity = p.Stock100;
                copy.Volume = "100ml";
                copy.ProductName = $"{p.Name} (100ml)";
                lowStockList.Add(copy);
            }
        }
        ViewBag.LowStockCount = lowStockList.Count;
        ViewBag.LowStockProducts = lowStockList.OrderBy(x => x.StockQuantity).Take(5).ToList();

        // Recent Orders list
        ViewBag.RecentOrders = orders.OrderByDescending(o => o.OrderDate).Take(5);

        return View();
    }

    private Product CloneProduct(Product p)
    {
        return new Product
        {
            ProductId = p.ProductId,
            ProductName = p.ProductName,
            Slug = p.Slug,
            InspiredBy = p.InspiredBy,
            ShortDescription = p.ShortDescription,
            FullDescription = p.FullDescription,
            Price = p.Price,
            ImageUrl = p.ImageUrl,
            CategoryId = p.CategoryId,
            Volume = p.Volume,
            GenderType = p.GenderType,
            ProductBadge = p.ProductBadge,
            IsFeatured = p.IsFeatured,
            IsBestSeller = p.IsBestSeller,
            IsNewArrival = p.IsNewArrival,
            OilConcentration = p.OilConcentration,
            LongevityText = p.LongevityText,
            LongevityRating = p.LongevityRating,
            SillageRating = p.SillageRating,
            NotesTop = p.NotesTop,
            NotesHeart = p.NotesHeart,
            NotesBase = p.NotesBase,
            StockQuantity = p.StockQuantity,
            IsCrueltyFree = p.IsCrueltyFree,
            DisplayOrder = p.DisplayOrder,
            SeoTitle = p.SeoTitle,
            SeoDescription = p.SeoDescription,
            IsActive = p.IsActive,
            IsDeleted = p.IsDeleted,
            CreatedDate = p.CreatedDate,
            UpdatedDate = p.UpdatedDate,
            Category = p.Category
        };
    }
}
