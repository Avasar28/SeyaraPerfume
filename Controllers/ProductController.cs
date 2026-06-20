using Microsoft.AspNetCore.Mvc;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Controllers;

public class ProductController : Controller
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<IActionResult> Index(
        string? search, 
        int? categoryId, 
        string? gender, 
        decimal? minPrice, 
        decimal? maxPrice, 
        string? size, 
        string? sortBy = "Latest")
    {
        var products = await _productRepository.GetFilteredProductsAsync(
            search, categoryId, gender, minPrice, maxPrice, size, sortBy);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return PartialView("_ProductGrid", products);
        }

        try
        {
            ViewBag.Categories = await _categoryRepository.GetAllAsync();
        }
        catch (Exception)
        {
            ViewBag.Categories = new List<Models.Category>
            {
                new Models.Category { Id = 1, Name = "Men" },
                new Models.Category { Id = 2, Name = "Women" },
                new Models.Category { Id = 3, Name = "Unisex" },
                new Models.Category { Id = 4, Name = "Daily Wear" },
                new Models.Category { Id = 5, Name = "Date Night" },
                new Models.Category { Id = 6, Name = "Festive Wear" }
            };
        }
        
        ViewBag.ActiveCategoryId = categoryId;
        ViewBag.ActiveGender = gender;
        ViewBag.ActiveSort = sortBy;
        ViewBag.ActiveSearch = search;
        ViewBag.ActiveSize = size;
        ViewBag.ActiveMinPrice = minPrice;
        ViewBag.ActiveMaxPrice = maxPrice;

        return View(products);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        IEnumerable<Models.Product> related;
        try 
        {
            related = await _productRepository.GetByCategoryIdAsync(product.CategoryId);
        }
        catch (Exception)
        {
            related = Enumerable.Empty<Models.Product>();
        }

        var viewModel = new ViewModels.ProductDetailViewModel
        {
            Product = product,
            RelatedProducts = related.Where(p => p.Id != id).Take(4)
        };

        // Seed Q&As for the Product details accordion
        ViewBag.Faqs = GetMockFaqs();

        return View(viewModel);
    }

    private IEnumerable<Models.FAQ> GetMockFaqs()
    {
        return new List<Models.FAQ>
        {
            new Models.FAQ { Question = "What is the concentration of Seyara Perfumes?", Answer = "All our perfumes are Extrait de Parfum formulations with a 30% concentration of natural perfume oils, which yields exceptional longevity of 8-12 hours." },
            new Models.FAQ { Question = "Are these perfumes cruelty-free?", Answer = "Yes. Seyara is strictly committed to cruelty-free formulations. We do not perform animal testing at any phase of our product development." },
            new Models.FAQ { Question = "How should I store my perfume?", Answer = "To keep your luxury fragrance in optimal condition, store it in a cool, dry place away from direct sunlight and temperature fluctuations." }
        };
    }
}
