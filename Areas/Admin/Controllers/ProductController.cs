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
public class ProductController : Controller
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IEmailService _emailService;
    private readonly string _connectionString;

    public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository, IEmailService emailService, IConfiguration configuration)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _emailService = emailService;
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var products = await _productRepository.GetAllAsync();
        var activeProducts = products.Where(p => !p.IsDeleted).ToList();
        return View(activeProducts);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        try
        {
            ViewBag.Categories = await _categoryRepository.GetAllAsync();
        }
        catch
        {
            ViewBag.Categories = GetMockCategories();
        }
        return View(new Product());
    }

    [HttpPost]
    public async Task<IActionResult> Create(Product model)
    {
        if (ModelState.IsValid)
        {
            model.Slug = model.Name.ToLower().Replace(" ", "-").Replace("'", "");
            model.CreatedDate = DateTime.UtcNow;
            
            var success = await _productRepository.AddAsync(model);
            if (success)
            {
                TempData["ProductSuccess"] = "Product created successfully!";
                try
                {
                    if (model.Stock50 < SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold)
                    {
                        await _emailService.SendLowStockAdminNotificationPlaceholderAsync(model.Name, "50ml", model.Stock50);
                    }
                    if (model.Stock100 < SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold)
                    {
                        await _emailService.SendLowStockAdminNotificationPlaceholderAsync(model.Name, "100ml", model.Stock100);
                    }
                }
                catch (Exception emailEx)
                {
                    Console.WriteLine($"Failed to send low stock warning: {emailEx.Message}");
                }
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", "Failed to save product in database repository.");
        }

        try
        {
            ViewBag.Categories = await _categoryRepository.GetAllAsync();
        }
        catch
        {
            ViewBag.Categories = GetMockCategories();
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        try
        {
            ViewBag.Categories = await _categoryRepository.GetAllAsync();
        }
        catch
        {
            ViewBag.Categories = GetMockCategories();
        }
        return View(product);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Product model)
    {
        if (ModelState.IsValid)
        {
            model.Slug = model.Name.ToLower().Replace(" ", "-").Replace("'", "");
            
            var success = await _productRepository.UpdateAsync(model);
            if (success)
            {
                TempData["ProductSuccess"] = "Product updated successfully!";
                try
                {
                    if (model.Stock50 < SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold)
                    {
                        await _emailService.SendLowStockAdminNotificationPlaceholderAsync(model.Name, "50ml", model.Stock50);
                    }
                    if (model.Stock100 < SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold)
                    {
                        await _emailService.SendLowStockAdminNotificationPlaceholderAsync(model.Name, "100ml", model.Stock100);
                    }
                }
                catch (Exception emailEx)
                {
                    Console.WriteLine($"Failed to send low stock warning: {emailEx.Message}");
                }
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", "Failed to save updates.");
        }

        try
        {
            ViewBag.Categories = await _categoryRepository.GetAllAsync();
        }
        catch
        {
            ViewBag.Categories = GetMockCategories();
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        bool dbSuccess = false;
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("UPDATE Products SET IsDeleted = 1 WHERE ProductId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            dbSuccess = res > 0;
        }
        catch
        {
            // Db offline fallback
        }

        var list = await _productRepository.GetAllAsync();
        var mockProd = list.FirstOrDefault(p => p.Id == id);
        if (mockProd != null)
        {
            mockProd.IsDeleted = true;
            dbSuccess = true;
        }

        if (dbSuccess)
        {
            TempData["ProductSuccess"] = "Product soft-deleted successfully.";
        }
        else
        {
            TempData["ProductError"] = "Failed to soft-delete product.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleStatus(int id, string type)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);

            string selectSql = type switch
            {
                "featured" => "SELECT IsFeatured FROM Products WHERE ProductId = @Id",
                "best" => "SELECT IsBestSeller FROM Products WHERE ProductId = @Id",
                "new" => "SELECT IsNewArrival FROM Products WHERE ProductId = @Id",
                "active" => "SELECT IsActive FROM Products WHERE ProductId = @Id",
                _ => ""
            };

            if (string.IsNullOrEmpty(selectSql))
            {
                return Json(new { success = false, message = "Invalid toggle type." });
            }

            await conn.OpenAsync();

            bool currentValue;

            using (var selectCmd = new SqlCommand(selectSql, conn))
            {
                selectCmd.Parameters.AddWithValue("@Id", id);

                var result = await selectCmd.ExecuteScalarAsync();

                if (result == null || result == DBNull.Value)
                {
                    return Json(new { success = false, message = "Product not found." });
                }

                currentValue = Convert.ToBoolean(result);
            }

            bool newValue = !currentValue;

            string updateSql = type switch
            {
                "featured" => "UPDATE Products SET IsFeatured = @Val, UpdatedDate = GETDATE() WHERE ProductId = @Id",
                "best" => "UPDATE Products SET IsBestSeller = @Val, UpdatedDate = GETDATE() WHERE ProductId = @Id",
                "new" => "UPDATE Products SET IsNewArrival = @Val, UpdatedDate = GETDATE() WHERE ProductId = @Id",
                "active" => "UPDATE Products SET IsActive = @Val, UpdatedDate = GETDATE() WHERE ProductId = @Id",
                _ => ""
            };

            using (var updateCmd = new SqlCommand(updateSql, conn))
            {
                updateCmd.Parameters.AddWithValue("@Val", newValue);
                updateCmd.Parameters.AddWithValue("@Id", id);

                await updateCmd.ExecuteNonQueryAsync();
            }

            return Json(new 
            { 
                success = true, 
                newValue = newValue,
                message = "Product status updated successfully." 
            });
        }
        catch (Exception ex)
        {
            return Json(new 
            { 
                success = false, 
                message = ex.Message 
            });
        }
    }

    private System.Collections.Generic.List<Category> GetMockCategories()
    {
        return new System.Collections.Generic.List<Category>
        {
            new Category { Id = 1, Name = "Men" },
            new Category { Id = 2, Name = "Women" },
            new Category { Id = 3, Name = "Unisex" },
            new Category { Id = 4, Name = "Daily Wear" },
            new Category { Id = 5, Name = "Date Night" },
            new Category { Id = 6, Name = "Festive Wear" }
        };
    }
}
