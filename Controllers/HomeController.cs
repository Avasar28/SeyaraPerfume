using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using SeyaraPerfume.ViewModels;
using SeyaraPerfume.Services;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SeyaraPerfume.Controllers;

public class HomeController : Controller
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISystemRepository _systemRepository;
    private readonly IEmailService _emailService;

    public HomeController(IProductRepository productRepository, ICategoryRepository categoryRepository, ISystemRepository systemRepository, IEmailService emailService)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _systemRepository = systemRepository;
        _emailService = emailService;
    }

    public async Task<IActionResult> Index()
    {
        IEnumerable<Product> featured;
        IEnumerable<Category> categories;

        try
        {
            featured = await _productRepository.GetFeaturedAsync();
            categories = await _categoryRepository.GetAllAsync();

            if (!featured.Any())
            {
                featured = GetMockFeaturedProducts();
            }
            if (!categories.Any())
            {
                categories = GetMockCategories();
            }
        }
        catch (Exception)
        {
            // Fallback to mock data if SQL database connection is not established/running
            featured = GetMockFeaturedProducts();
            categories = GetMockCategories();
        }

        var viewModel = new HomeViewModel
        {
            FeaturedProducts = featured,
            Categories = categories
        };

        return View(viewModel);
    }

    private IEnumerable<Product> GetMockFeaturedProducts()
    {
        var categoryUnisex = new Category { Id = 3, Name = "Unisex" };
        var categoryWomen = new Category { Id = 2, Name = "Women" };
        var categoryMen = new Category { Id = 1, Name = "Men" };

        var products = new List<Product>
        {
            new Product
            {
                Id = 1,
                Name = "Seyara Azure Oud",
                Slug = "seyara-azure-oud",
                InspiredBy = "Inspired by deep oriental oud & warm amberwood",
                ShortDescription = "A rich, hypnotic blend of blue saffron, warm amber, and precious agarwood.",
                Price = 1199.00m,
                Volume = "50ml",
                ImageUrl = "/images/products/azure-oud-1.jpg",
                CategoryId = 3,
                NotesTop = "Bergamot, Cardamom",
                NotesHeart = "Turkish Rose, Saffron",
                NotesBase = "Oud, Amberwood, Cedarwood",
                LongevityRating = 9.0,
                SillageRating = 8.5,
                IsFeatured = true,
                ProductBadge = "Best Seller",
                Category = categoryUnisex
            },
            new Product
            {
                Id = 2,
                Name = "Seyara Santal Breeze",
                Slug = "seyara-santal-breeze",
                InspiredBy = "Inspired by creamy sandalwood and green cardamoms",
                ShortDescription = "A soft, woodsy signature fragrance combining violet leaves, papyrus, and leather.",
                Price = 1099.00m,
                Volume = "50ml",
                ImageUrl = "/images/products/santal-breeze-1.jpg",
                CategoryId = 3,
                NotesTop = "Cardamom, Violet Leaves",
                NotesHeart = "Iris, Papyrus, Amber",
                NotesBase = "Sandalwood, Leather, Cedarwood",
                LongevityRating = 8.5,
                SillageRating = 8.0,
                IsFeatured = true,
                ProductBadge = "Signature",
                Category = categoryUnisex
            },
            new Product
            {
                Id = 3,
                Name = "Seyara Rose Nectar",
                Slug = "seyara-rose-nectar",
                InspiredBy = "Inspired by Turkish rose, litchi & sweet vanilla",
                ShortDescription = "A sweet, powdery floral experience with peony, rose petals, and cashmere.",
                Price = 999.00m,
                Volume = "50ml",
                ImageUrl = "/images/products/rose-nectar-1.jpg",
                CategoryId = 2,
                NotesTop = "Litchi, Rhubarb, Bergamot",
                NotesHeart = "Turkish Rose, Peony, Musk",
                NotesBase = "Vanilla, Cashmeran, Vetiver",
                LongevityRating = 8.0,
                SillageRating = 7.5,
                IsFeatured = true,
                ProductBadge = "New Arrival",
                Category = categoryWomen
            },
            new Product
            {
                Id = 4,
                Name = "Seyara Saffron Dusk",
                Slug = "seyara-saffron-dusk",
                InspiredBy = "Inspired by black violet, saffron, and rich leather",
                ShortDescription = "An intense, masculine signature displaying pomelo, leather, and dark violet.",
                Price = 1299.00m,
                Volume = "50ml",
                ImageUrl = "/images/products/saffron-dusk-1.jpg",
                CategoryId = 1,
                NotesTop = "Saffron, Juniper Berries, Pomelo",
                NotesHeart = "Black Violet, Leather, Rose",
                NotesBase = "Cashmeran, Vetiver, Raspberry",
                LongevityRating = 9.5,
                SillageRating = 9.0,
                IsFeatured = true,
                ProductBadge = "Intense",
                Category = categoryMen
            }
        };

        return products;
    }

    private IEnumerable<Category> GetMockCategories()
    {
        return new List<Category>
        {
            new Category { Id = 1, Name = "Men", Description = "Refined masculine scents.", ImageUrl = "/images/categories/men.jpg" },
            new Category { Id = 2, Name = "Women", Description = "Elegant feminine scents.", ImageUrl = "/images/categories/women.jpg" },
            new Category { Id = 3, Name = "Unisex", Description = "Universal fragrance collections.", ImageUrl = "/images/categories/unisex.jpg" },
            new Category { Id = 4, Name = "Daily Wear", Description = "Light daily refreshers.", ImageUrl = "/images/categories/daily.jpg" },
            new Category { Id = 5, Name = "Date Night", Description = "Sensual romantic scents.", ImageUrl = "/images/categories/date.jpg" },
            new Category { Id = 6, Name = "Festive Wear", Description = "Grand traditional aromas.", ImageUrl = "/images/categories/festive.jpg" }
        };
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Contact()
    {
        return View(new ContactInquiry());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactInquiry model)
    {
        if (ModelState.IsValid)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.IsReplied = false;
            
            var success = await _systemRepository.AddInquiryAsync(model);
            if (success)
            {
                await _emailService.SendContactInquiryAdminNotificationAsync(model.Name, model.Email, model.Subject, model.Message);
                ViewBag.SuccessMessage = "Your inquiry has been submitted successfully. We will get back to you shortly!";
                return View(new ContactInquiry());
            }
            ModelState.AddModelError("", "Something went wrong. Please try again.");
        }
        return View(model);
    }
}
