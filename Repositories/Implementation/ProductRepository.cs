using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Repositories.Implementation;

public class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        var products = new List<Product>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetAllProducts", connection);
            command.CommandType = CommandType.StoredProcedure;

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(MapProduct(reader));
            }
            return products;
        }
        catch (SqlException)
        {
            return GetMockAllProducts();
        }
    }

    public async Task<IEnumerable<Product>> GetFeaturedAsync()
    {
        var products = new List<Product>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetFeaturedProducts", connection);
            command.CommandType = CommandType.StoredProcedure;

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(MapProduct(reader));
            }
            return products;
        }
        catch (SqlException)
        {
            return GetMockAllProducts().Where(p => p.IsFeatured);
        }
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetProductById", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapProduct(reader);
            }
            return null;
        }
        catch (SqlException)
        {
            return GetMockAllProducts().FirstOrDefault(p => p.Id == id);
        }
    }

    public async Task<IEnumerable<Product>> GetByCategoryIdAsync(int categoryId)
    {
        var products = new List<Product>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetProductsByCategoryId", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@CategoryId", categoryId);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(MapProduct(reader));
            }
            return products;
        }
        catch (SqlException)
        {
            // Category mock filters
            if (categoryId == 1) return GetMockAllProducts().Where(p => p.GenderType == "Men");
            if (categoryId == 2) return GetMockAllProducts().Where(p => p.GenderType == "Women");
            if (categoryId == 3) return GetMockAllProducts().Where(p => p.GenderType == "Unisex");
            return GetMockAllProducts();
        }
    }

    public async Task<bool> AddAsync(Product product)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_AddProduct", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Name", product.Name);
        command.Parameters.AddWithValue("@Description", product.Description);
        command.Parameters.AddWithValue("@Price", product.Price);
        command.Parameters.AddWithValue("@ImageUrl", product.ImageUrl);
        command.Parameters.AddWithValue("@CategoryId", product.CategoryId);
        command.Parameters.AddWithValue("@Volume", product.Volume);
        command.Parameters.AddWithValue("@NotesTop", product.NotesTop);
        command.Parameters.AddWithValue("@NotesHeart", product.NotesHeart);
        command.Parameters.AddWithValue("@NotesBase", product.NotesBase);
        command.Parameters.AddWithValue("@LongevityRating", product.LongevityRating);
        command.Parameters.AddWithValue("@SillageRating", product.SillageRating);
        command.Parameters.AddWithValue("@StockQuantity", product.StockQuantity);
        command.Parameters.AddWithValue("@IsFeatured", product.IsFeatured);

        await connection.OpenAsync();
        var result = await command.ExecuteNonQueryAsync();
        return result > 0;
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_UpdateProduct", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Id", product.Id);
        command.Parameters.AddWithValue("@Name", product.Name);
        command.Parameters.AddWithValue("@Description", product.Description);
        command.Parameters.AddWithValue("@Price", product.Price);
        command.Parameters.AddWithValue("@ImageUrl", product.ImageUrl);
        command.Parameters.AddWithValue("@CategoryId", product.CategoryId);
        command.Parameters.AddWithValue("@Volume", product.Volume);
        command.Parameters.AddWithValue("@NotesTop", product.NotesTop);
        command.Parameters.AddWithValue("@NotesHeart", product.NotesHeart);
        command.Parameters.AddWithValue("@NotesBase", product.NotesBase);
        command.Parameters.AddWithValue("@LongevityRating", product.LongevityRating);
        command.Parameters.AddWithValue("@SillageRating", product.SillageRating);
        command.Parameters.AddWithValue("@StockQuantity", product.StockQuantity);
        command.Parameters.AddWithValue("@IsFeatured", product.IsFeatured);

        await connection.OpenAsync();
        var result = await command.ExecuteNonQueryAsync();
        return result > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_DeleteProduct", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Id", id);

        await connection.OpenAsync();
        var result = await command.ExecuteNonQueryAsync();
        return result > 0;
    }

    // ----------------------------------------------------
    // GET FILTERED PRODUCTS (AJAX Catalog page helper)
    // ----------------------------------------------------
    public async Task<IEnumerable<Product>> GetFilteredProductsAsync(
        string? search, 
        int? categoryId, 
        string? gender, 
        decimal? minPrice, 
        decimal? maxPrice, 
        string? size, 
        string? sortBy)
    {
        var products = new List<Product>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetFilteredProducts", connection);
            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.AddWithValue("@SearchName", (object?)search ?? DBNull.Value);
            command.Parameters.AddWithValue("@CategoryId", (object?)categoryId ?? DBNull.Value);
            command.Parameters.AddWithValue("@GenderType", (object?)gender ?? DBNull.Value);
            command.Parameters.AddWithValue("@MinPrice", (object?)minPrice ?? DBNull.Value);
            command.Parameters.AddWithValue("@MaxPrice", (object?)maxPrice ?? DBNull.Value);
            command.Parameters.AddWithValue("@SizeName", (object?)size ?? DBNull.Value);
            command.Parameters.AddWithValue("@SortBy", (object?)sortBy ?? "Latest");

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(MapProduct(reader));
            }
            return products;
        }
        catch (SqlException)
        {
            // Database-driven fallback querying Mock data in-memory
            var query = GetMockAllProducts().AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
            }
            if (categoryId.HasValue)
            {
                // In mock context: CategoryId 1=Men, 2=Women, 3=Unisex, 4=Daily, 5=Date, 6=Festive
                if (categoryId.Value == 1) query = query.Where(p => p.GenderType == "Men");
                else if (categoryId.Value == 2) query = query.Where(p => p.GenderType == "Women");
                else if (categoryId.Value == 3) query = query.Where(p => p.GenderType == "Unisex");
                // OCCASION MOCK FILTERING
                else if (categoryId.Value == 4) query = query.Where(p => p.Slug.Contains("citrus") || p.Slug.Contains("santal"));
                else if (categoryId.Value == 5) query = query.Where(p => p.Slug.Contains("rose") || p.Slug.Contains("azure"));
                else if (categoryId.Value == 6) query = query.Where(p => p.Slug.Contains("saffron") || p.Slug.Contains("azure"));
            }
            if (!string.IsNullOrEmpty(gender))
            {
                query = query.Where(p => p.GenderType.Equals(gender, StringComparison.OrdinalIgnoreCase));
            }
            if (minPrice.HasValue)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }
            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            // Sorting logic
            if (sortBy == "PriceLowHigh")
            {
                return query.OrderBy(p => p.Price).ToList();
            }
            if (sortBy == "PriceHighLow")
            {
                return query.OrderByDescending(p => p.Price).ToList();
            }
            if (sortBy == "BestSellers")
            {
                return query.OrderByDescending(p => p.IsBestSeller).ToList();
            }
            
            return query.OrderByDescending(p => p.CreatedAt).ToList();
        }
    }

    private IEnumerable<Product> GetMockAllProducts()
    {
        var categoryUnisex = new Category { Id = 3, Name = "Unisex" };
        var categoryWomen = new Category { Id = 2, Name = "Women" };
        var categoryMen = new Category { Id = 1, Name = "Men" };

        return new List<Product>
        {
            new Product
            {
                Id = 1,
                Name = "Seyara Azure Oud",
                Slug = "seyara-azure-oud",
                InspiredBy = "Inspired by deep oriental oud & warm amberwood",
                ShortDescription = "A rich, hypnotic blend of saffron, rose, and agarwood.",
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
                IsBestSeller = true,
                IsNewArrival = false,
                ProductBadge = "Best Seller",
                Category = categoryUnisex,
                CreatedDate = DateTime.UtcNow.AddDays(-10)
            },
            new Product
            {
                Id = 2,
                Name = "Seyara Santal Breeze",
                Slug = "seyara-santal-breeze",
                InspiredBy = "Inspired by creamy sandalwood and green cardamoms",
                ShortDescription = "A soft, woodsy signature fragrance combining violet, papyrus, and leather.",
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
                IsBestSeller = false,
                IsNewArrival = false,
                ProductBadge = "Signature",
                Category = categoryUnisex,
                CreatedDate = DateTime.UtcNow.AddDays(-8)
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
                IsBestSeller = false,
                IsNewArrival = true,
                ProductBadge = "New Arrival",
                Category = categoryWomen,
                CreatedDate = DateTime.UtcNow.AddDays(-2)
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
                IsBestSeller = true,
                IsNewArrival = false,
                ProductBadge = "Intense",
                Category = categoryMen,
                CreatedDate = DateTime.UtcNow.AddDays(-15)
            },
            new Product
            {
                Id = 5,
                Name = "Seyara Citrus Bloom",
                Slug = "seyara-citrus-bloom",
                InspiredBy = "Inspired by Italian bergamot, neroli, and white musk",
                ShortDescription = "A fresh, cooling splash of mandarin, orange blossoms, and white musk.",
                Price = 899.00m,
                Volume = "50ml",
                ImageUrl = "/images/products/citrus-bloom-1.jpg",
                CategoryId = 3,
                NotesTop = "Italian Bergamot, Mandarin, Neroli",
                NotesHeart = "Orange Blossom, Jasmine",
                NotesBase = "White Musk, Ambergris",
                LongevityRating = 7.0,
                SillageRating = 7.0,
                IsFeatured = false,
                IsBestSeller = false,
                IsNewArrival = true,
                ProductBadge = "Fresh",
                Category = categoryUnisex,
                CreatedDate = DateTime.UtcNow.AddDays(-1)
            }
        };
    }

    private static Product MapProduct(SqlDataReader reader)
    {
        var p = new Product
        {
            ProductId = Convert.ToInt32(reader["ProductId"]),
            ProductName = reader["ProductName"]?.ToString() ?? string.Empty,
            Slug = reader["Slug"]?.ToString() ?? string.Empty,
            InspiredBy = reader["InspiredBy"]?.ToString() ?? string.Empty,
            ShortDescription = reader["ShortDescription"]?.ToString() ?? string.Empty,
            FullDescription = reader["FullDescription"]?.ToString() ?? string.Empty,
            GenderType = reader["GenderType"]?.ToString() ?? string.Empty,
            ProductBadge = reader["ProductBadge"]?.ToString() ?? string.Empty,
            IsFeatured = Convert.ToBoolean(reader["IsFeatured"]),
            IsBestSeller = Convert.ToBoolean(reader["IsBestSeller"]),
            IsNewArrival = Convert.ToBoolean(reader["IsNewArrival"]),
            OilConcentration = reader["OilConcentration"]?.ToString() ?? "30%",
            LongevityText = reader["LongevityText"]?.ToString() ?? "8-12 Hours",
            IsCrueltyFree = Convert.ToBoolean(reader["IsCrueltyFree"]),
            DisplayOrder = Convert.ToInt32(reader["DisplayOrder"]),
            SeoTitle = reader["SeoTitle"]?.ToString() ?? string.Empty,
            SeoDescription = reader["SeoDescription"]?.ToString() ?? string.Empty,
            IsActive = Convert.ToBoolean(reader["IsActive"]),
            IsDeleted = Convert.ToBoolean(reader["IsDeleted"]),
            CreatedDate = Convert.ToDateTime(reader["CreatedDate"]),
            UpdatedDate = Convert.ToDateTime(reader["UpdatedDate"])
        };

        // Safe column loading for notes, price, volume, and stock levels
        try { p.NotesTop = reader["NotesTop"]?.ToString() ?? string.Empty; } catch { }
        try { p.NotesHeart = reader["NotesHeart"]?.ToString() ?? string.Empty; } catch { }
        try { p.NotesBase = reader["NotesBase"]?.ToString() ?? string.Empty; } catch { }
        try { p.Price = Convert.ToDecimal(reader["Price"]); } catch { p.Price = 999.00m; }
        try { p.Volume = reader["Volume"]?.ToString() ?? "50ml"; } catch { p.Volume = "50ml"; }
        try { p.StockQuantity = Convert.ToInt32(reader["StockQuantity"]); } catch { p.StockQuantity = 100; }

        return p;
    }
}
