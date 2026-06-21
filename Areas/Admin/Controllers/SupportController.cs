using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Threading.Tasks;

namespace SeyaraPerfume.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SupportController : Controller
{
    private readonly ISystemRepository _systemRepository;
    private readonly ICategoryRepository _categoryRepository;

    public SupportController(ISystemRepository systemRepository, ICategoryRepository categoryRepository)
    {
        _systemRepository = systemRepository;
        _categoryRepository = categoryRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try { ViewBag.Categories = await _categoryRepository.GetAllAsync(); } catch { ViewBag.Categories = new System.Collections.Generic.List<Category>(); }
        ViewBag.Coupons = await _systemRepository.GetAllCouponsAsync();
        ViewBag.Banners = await _systemRepository.GetAllBannersAsync();
        ViewBag.Faqs = await _systemRepository.GetAllFaqsAsync();
        ViewBag.Inquiries = await _systemRepository.GetAllInquiriesAsync();

        return View();
    }

    // =============================================
    // CATEGORY MANAGEMENT
    // =============================================
    [HttpPost]
    public async Task<IActionResult> CreateCategory(string categoryName, string? description, string? imageUrl)
    {
        if (!string.IsNullOrWhiteSpace(categoryName))
        {
            var cat = new Category
            {
                Name = categoryName,
                Description = description ?? string.Empty,
                ImageUrl = imageUrl ?? "/images/categories/placeholder.jpg"
            };
            try
            {
                await _categoryRepository.AddAsync(cat);
                TempData["SupportSuccess"] = "Category created successfully!";
            }
            catch
            {
                TempData["SupportError"] = "Failed to save Category.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        try
        {
            await _categoryRepository.DeleteAsync(id);
            TempData["SupportSuccess"] = "Category deleted successfully.";
        }
        catch
        {
            TempData["SupportError"] = "Failed to delete Category.";
        }
        return RedirectToAction(nameof(Index));
    }

    // =============================================
    // COUPON MANAGEMENT
    // =============================================
    [HttpPost]
    public async Task<IActionResult> CreateCoupon(Coupon model)
    {
        if (ModelState.IsValid)
        {
            model.CouponCode = model.CouponCode.ToUpper();
            var success = await _systemRepository.AddCouponAsync(model);
            if (success)
            {
                TempData["SupportSuccess"] = $"Coupon '{model.CouponCode}' created successfully!";
            }
            else
            {
                TempData["SupportError"] = "Failed to create Coupon.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCoupon(int id)
    {
        var success = await _systemRepository.DeleteCouponAsync(id);
        if (success)
        {
            TempData["SupportSuccess"] = "Coupon deleted successfully.";
        }
        else
        {
            TempData["SupportError"] = "Failed to delete Coupon.";
        }
        return RedirectToAction(nameof(Index));
    }

    // =============================================
    // BANNER MANAGEMENT
    // =============================================
    [HttpPost]
    public async Task<IActionResult> CreateBanner(Banner model)
    {
        var success = await _systemRepository.AddBannerAsync(model);
        if (success)
        {
            TempData["SupportSuccess"] = "Banner created successfully!";
        }
        else
        {
            TempData["SupportError"] = "Failed to create Banner.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteBanner(int id)
    {
        var success = await _systemRepository.DeleteBannerAsync(id);
        if (success)
        {
            TempData["SupportSuccess"] = "Banner deleted successfully.";
        }
        else
        {
            TempData["SupportError"] = "Failed to delete Banner.";
        }
        return RedirectToAction(nameof(Index));
    }

    // =============================================
    // FAQ MANAGEMENT
    // =============================================
    [HttpPost]
    public async Task<IActionResult> CreateFaq(FAQ model)
    {
        var success = await _systemRepository.AddFaqAsync(model);
        if (success)
        {
            TempData["SupportSuccess"] = "FAQ item created successfully!";
        }
        else
        {
            TempData["SupportError"] = "Failed to create FAQ item.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteFaq(int id)
    {
        var success = await _systemRepository.DeleteFaqAsync(id);
        if (success)
        {
            TempData["SupportSuccess"] = "FAQ item deleted successfully.";
        }
        else
        {
            TempData["SupportError"] = "Failed to delete FAQ item.";
        }
        return RedirectToAction(nameof(Index));
    }

    // =============================================
    // CONTACT INQUIRY MANAGEMENT
    // =============================================
    [HttpPost]
    public async Task<IActionResult> MarkInquiryReplied(int id)
    {
        var success = await _systemRepository.MarkAsRepliedAsync(id);
        if (success)
        {
            TempData["SupportSuccess"] = "Inquiry marked as replied.";
        }
        else
        {
            TempData["SupportError"] = "Failed to update inquiry status.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteInquiry(int id)
    {
        var success = await _systemRepository.DeleteInquiryAsync(id);
        if (success)
        {
            TempData["SupportSuccess"] = "Inquiry deleted successfully.";
        }
        else
        {
            TempData["SupportError"] = "Failed to delete inquiry.";
        }
        return RedirectToAction(nameof(Index));
    }

    // =============================================
    // PAYMENT SETTINGS
    // =============================================
    [HttpPost]
    public IActionResult ToggleCod(bool enable)
    {
        SeyaraPerfume.Helpers.PaymentSettings.IsCodEnabled = enable;
        TempData["SupportSuccess"] = $"Cash on Delivery has been {(enable ? "Enabled" : "Disabled")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateStoreSettings(decimal shippingCharge, decimal freeShippingMinAmount, bool isCodEnabled, decimal taxPercentage, string deliveryEstimateMessage, int lowStockThreshold)
    {
        SeyaraPerfume.Helpers.StoreSettings.ShippingCharge = shippingCharge;
        SeyaraPerfume.Helpers.StoreSettings.FreeShippingMinAmount = freeShippingMinAmount;
        SeyaraPerfume.Helpers.StoreSettings.IsCodEnabled = isCodEnabled;
        SeyaraPerfume.Helpers.StoreSettings.TaxPercentage = taxPercentage;
        SeyaraPerfume.Helpers.StoreSettings.DeliveryEstimateMessage = deliveryEstimateMessage ?? string.Empty;
        SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold = lowStockThreshold;

        TempData["SupportSuccess"] = "Store settings updated successfully!";
        return RedirectToAction(nameof(Index));
    }
}
