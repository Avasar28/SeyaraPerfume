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

    private void PopulateMockSizes(Product product)
    {
        product.Price50 = product.Price;
        product.OriginalPrice50 = product.Price;
        product.Stock50 = product.StockQuantity;
        product.Sku50 = $"SEYARA-{product.Name.Replace(" ", "-").ToUpper()}-50";

        product.Price100 = product.Price + 500.00m;
        product.OriginalPrice100 = product.Price + 500.00m;
        product.Stock100 = product.StockQuantity > 0 ? product.StockQuantity - 2 : 15;
        if (product.Stock100 < 0) product.Stock100 = 0;
        product.Sku100 = $"SEYARA-{product.Name.Replace(" ", "-").ToUpper()}-100";
    }

    private async Task PopulateSizesAsync(Product product)
    {
        if (product == null) return;
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(
                "SELECT ProductSizeId, ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive FROM ProductSizes WHERE ProductId = @ProductId", 
                connection);
            command.Parameters.AddWithValue("@ProductId", product.ProductId);
            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var sizeName = reader["SizeName"]?.ToString() ?? string.Empty;
                var originalPrice = Convert.ToDecimal(reader["OriginalPrice"]);
                var salePrice = Convert.ToDecimal(reader["SalePrice"]);
                var stock = Convert.ToInt32(reader["StockQuantity"]);
                var sku = reader["SKU"]?.ToString() ?? string.Empty;

                if (sizeName.Equals("50ml", StringComparison.OrdinalIgnoreCase))
                {
                    product.Price50 = salePrice;
                    product.OriginalPrice50 = originalPrice;
                    product.Stock50 = stock;
                    product.Sku50 = sku;
                }
                else if (sizeName.Equals("100ml", StringComparison.OrdinalIgnoreCase))
                {
                    product.Price100 = salePrice;
                    product.OriginalPrice100 = originalPrice;
                    product.Stock100 = stock;
                    product.Sku100 = sku;
                }
            }
        }
        catch (SqlException)
        {
            PopulateMockSizes(product);
        }
    }

    private async Task PopulateSizesAsync(IEnumerable<Product> products)
    {
        if (products == null || !products.Any()) return;
        try
        {
            using var connection = new SqlConnection(_connectionString);
            var productIds = products.Select(p => p.ProductId).ToList();
            if (!productIds.Any()) return;

            using var command = new SqlCommand(
                $"SELECT ProductSizeId, ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive FROM ProductSizes WHERE ProductId IN ({string.Join(",", productIds)})", 
                connection);
            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            
            var productDict = products.ToDictionary(p => p.ProductId);
            while (await reader.ReadAsync())
            {
                var productId = Convert.ToInt32(reader["ProductId"]);
                if (!productDict.TryGetValue(productId, out var product)) continue;

                var sizeName = reader["SizeName"]?.ToString() ?? string.Empty;
                var originalPrice = Convert.ToDecimal(reader["OriginalPrice"]);
                var salePrice = Convert.ToDecimal(reader["SalePrice"]);
                var stock = Convert.ToInt32(reader["StockQuantity"]);
                var sku = reader["SKU"]?.ToString() ?? string.Empty;

                if (sizeName.Equals("50ml", StringComparison.OrdinalIgnoreCase))
                {
                    product.Price50 = salePrice;
                    product.OriginalPrice50 = originalPrice;
                    product.Stock50 = stock;
                    product.Sku50 = sku;
                }
                else if (sizeName.Equals("100ml", StringComparison.OrdinalIgnoreCase))
                {
                    product.Price100 = salePrice;
                    product.OriginalPrice100 = originalPrice;
                    product.Stock100 = stock;
                    product.Sku100 = sku;
                }
            }
        }
        catch (SqlException)
        {
            foreach (var p in products)
            {
                PopulateMockSizes(p);
            }
        }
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
            await PopulateSizesAsync(products);
            return products;
        }
        catch (SqlException)
        {
            var mocks = GetMockAllProducts().ToList();
            foreach (var p in mocks)
            {
                PopulateMockSizes(p);
            }
            return mocks;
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
            await PopulateSizesAsync(products);
            return products;
        }
        catch (SqlException)
        {
            var mocks = GetMockAllProducts().Where(p => p.IsFeatured).ToList();
            foreach (var p in mocks)
            {
                PopulateMockSizes(p);
            }
            return mocks;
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
                var product = MapProduct(reader);
                await PopulateSizesAsync(product);
                return product;
            }
            return null;
        }
        catch (SqlException)
        {
            var mock = GetMockAllProducts().FirstOrDefault(p => p.Id == id);
            if (mock != null)
            {
                PopulateMockSizes(mock);
            }
            return mock;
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
            await PopulateSizesAsync(products);
            return products;
        }
        catch (SqlException)
        {
            List<Product> mocks;
            if (categoryId == 1) mocks = GetMockAllProducts().Where(p => p.GenderType == "Men").ToList();
            else if (categoryId == 2) mocks = GetMockAllProducts().Where(p => p.GenderType == "Women").ToList();
            else if (categoryId == 3) mocks = GetMockAllProducts().Where(p => p.GenderType == "Unisex").ToList();
            else mocks = GetMockAllProducts().ToList();

            foreach (var p in mocks)
            {
                PopulateMockSizes(p);
            }
            return mocks;
        }
    }

    public async Task<bool> AddAsync(Product product)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var command = new SqlCommand("sp_AddProduct", connection, transaction);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Name", product.Name);
            command.Parameters.AddWithValue("@Description", product.Description);
            command.Parameters.AddWithValue("@Price", product.Price50 > 0 ? product.Price50 : product.Price);
            command.Parameters.AddWithValue("@ImageUrl", product.ImageUrl);
            command.Parameters.AddWithValue("@CategoryId", product.CategoryId);
            command.Parameters.AddWithValue("@Volume", "50ml");
            command.Parameters.AddWithValue("@NotesTop", product.NotesTop);
            command.Parameters.AddWithValue("@NotesHeart", product.NotesHeart);
            command.Parameters.AddWithValue("@NotesBase", product.NotesBase);
            command.Parameters.AddWithValue("@LongevityRating", product.LongevityRating);
            command.Parameters.AddWithValue("@SillageRating", product.SillageRating);
            command.Parameters.AddWithValue("@StockQuantity", product.Stock50);
            command.Parameters.AddWithValue("@IsFeatured", product.IsFeatured);

            var newIdObj = await command.ExecuteScalarAsync();
            if (newIdObj == null || newIdObj == DBNull.Value)
            {
                throw new InvalidOperationException("Failed to retrieve the new Product ID.");
            }
            int newId = Convert.ToInt32(newIdObj);
            product.ProductId = newId;

            // Clear any automatic inserts to avoid SKU / size constraint issues
            using var deleteCmd = new SqlCommand("DELETE FROM ProductSizes WHERE ProductId = @ProductId", connection, transaction);
            deleteCmd.Parameters.AddWithValue("@ProductId", newId);
            await deleteCmd.ExecuteNonQueryAsync();

            // Insert 50ml size
            using var insert50 = new SqlCommand(
                "INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive) VALUES (@ProductId, '50ml', @SKU, @OriginalPrice, @SalePrice, @StockQuantity, 1)", 
                connection, transaction);
            insert50.Parameters.AddWithValue("@ProductId", newId);
            insert50.Parameters.AddWithValue("@SKU", !string.IsNullOrEmpty(product.Sku50) ? product.Sku50 : $"SKU-{newId}-50ML");
            insert50.Parameters.AddWithValue("@OriginalPrice", product.OriginalPrice50 > 0 ? product.OriginalPrice50 : product.Price50);
            insert50.Parameters.AddWithValue("@SalePrice", product.Price50);
            insert50.Parameters.AddWithValue("@StockQuantity", product.Stock50);
            await insert50.ExecuteNonQueryAsync();

            // Insert 100ml size
            using var insert100 = new SqlCommand(
                "INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive) VALUES (@ProductId, '100ml', @SKU, @OriginalPrice, @SalePrice, @StockQuantity, 1)", 
                connection, transaction);
            insert100.Parameters.AddWithValue("@ProductId", newId);
            insert100.Parameters.AddWithValue("@SKU", !string.IsNullOrEmpty(product.Sku100) ? product.Sku100 : $"SKU-{newId}-100ML");
            insert100.Parameters.AddWithValue("@OriginalPrice", product.OriginalPrice100 > 0 ? product.OriginalPrice100 : product.Price100);
            insert100.Parameters.AddWithValue("@SalePrice", product.Price100);
            insert100.Parameters.AddWithValue("@StockQuantity", product.Stock100);
            await insert100.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return true;
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var command = new SqlCommand("sp_UpdateProduct", connection, transaction);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Id", product.Id);
            command.Parameters.AddWithValue("@Name", product.Name);
            command.Parameters.AddWithValue("@Description", product.Description);
            command.Parameters.AddWithValue("@Price", product.Price50 > 0 ? product.Price50 : product.Price);
            command.Parameters.AddWithValue("@ImageUrl", product.ImageUrl);
            command.Parameters.AddWithValue("@CategoryId", product.CategoryId);
            command.Parameters.AddWithValue("@Volume", "50ml");
            command.Parameters.AddWithValue("@NotesTop", product.NotesTop);
            command.Parameters.AddWithValue("@NotesHeart", product.NotesHeart);
            command.Parameters.AddWithValue("@NotesBase", product.NotesBase);
            command.Parameters.AddWithValue("@LongevityRating", product.LongevityRating);
            command.Parameters.AddWithValue("@SillageRating", product.SillageRating);
            command.Parameters.AddWithValue("@StockQuantity", product.Stock50);
            command.Parameters.AddWithValue("@IsFeatured", product.IsFeatured);

            await command.ExecuteNonQueryAsync();

            // Clear existing ProductSizes for this product
            using var deleteCmd = new SqlCommand("DELETE FROM ProductSizes WHERE ProductId = @ProductId", connection, transaction);
            deleteCmd.Parameters.AddWithValue("@ProductId", product.Id);
            await deleteCmd.ExecuteNonQueryAsync();

            // Insert 50ml size
            using var insert50 = new SqlCommand(
                "INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive) VALUES (@ProductId, '50ml', @SKU, @OriginalPrice, @SalePrice, @StockQuantity, 1)", 
                connection, transaction);
            insert50.Parameters.AddWithValue("@ProductId", product.Id);
            insert50.Parameters.AddWithValue("@SKU", !string.IsNullOrEmpty(product.Sku50) ? product.Sku50 : $"SKU-{product.Id}-50ML");
            insert50.Parameters.AddWithValue("@OriginalPrice", product.OriginalPrice50 > 0 ? product.OriginalPrice50 : product.Price50);
            insert50.Parameters.AddWithValue("@SalePrice", product.Price50);
            insert50.Parameters.AddWithValue("@StockQuantity", product.Stock50);
            await insert50.ExecuteNonQueryAsync();

            // Insert 100ml size
            using var insert100 = new SqlCommand(
                "INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive) VALUES (@ProductId, '100ml', @SKU, @OriginalPrice, @SalePrice, @StockQuantity, 1)", 
                connection, transaction);
            insert100.Parameters.AddWithValue("@ProductId", product.Id);
            insert100.Parameters.AddWithValue("@SKU", !string.IsNullOrEmpty(product.Sku100) ? product.Sku100 : $"SKU-{product.Id}-100ML");
            insert100.Parameters.AddWithValue("@OriginalPrice", product.OriginalPrice100 > 0 ? product.OriginalPrice100 : product.Price100);
            insert100.Parameters.AddWithValue("@SalePrice", product.Price100);
            insert100.Parameters.AddWithValue("@StockQuantity", product.Stock100);
            await insert100.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return true;
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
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

    public async Task<ProductSize?> GetSizeByProductAndVolumeAsync(int productId, string sizeName)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(
                "SELECT ProductSizeId, ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive FROM ProductSizes WHERE ProductId = @ProductId AND SizeName = @SizeName",
                connection);
            command.Parameters.AddWithValue("@ProductId", productId);
            command.Parameters.AddWithValue("@SizeName", sizeName);
            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new ProductSize
                {
                    ProductSizeId = Convert.ToInt32(reader["ProductSizeId"]),
                    ProductId = Convert.ToInt32(reader["ProductId"]),
                    SizeName = reader["SizeName"]?.ToString() ?? string.Empty,
                    SKU = reader["SKU"]?.ToString() ?? string.Empty,
                    OriginalPrice = Convert.ToDecimal(reader["OriginalPrice"]),
                    SalePrice = Convert.ToDecimal(reader["SalePrice"]),
                    StockQuantity = Convert.ToInt32(reader["StockQuantity"]),
                    IsActive = Convert.ToBoolean(reader["IsActive"])
                };
            }
            return null;
        }
        catch (SqlException)
        {
            var mockProduct = GetMockAllProducts().FirstOrDefault(p => p.Id == productId);
            if (mockProduct != null)
            {
                PopulateMockSizes(mockProduct);
                if (sizeName.Equals("50ml", StringComparison.OrdinalIgnoreCase))
                {
                    return new ProductSize
                    {
                        ProductSizeId = productId * 2 - 1,
                        ProductId = productId,
                        SizeName = "50ml",
                        SKU = mockProduct.Sku50,
                        OriginalPrice = mockProduct.OriginalPrice50,
                        SalePrice = mockProduct.Price50,
                        StockQuantity = mockProduct.Stock50,
                        IsActive = true
                    };
                }
                else if (sizeName.Equals("100ml", StringComparison.OrdinalIgnoreCase))
                {
                    return new ProductSize
                    {
                        ProductSizeId = productId * 2,
                        ProductId = productId,
                        SizeName = "100ml",
                        SKU = mockProduct.Sku100,
                        OriginalPrice = mockProduct.OriginalPrice100,
                        SalePrice = mockProduct.Price100,
                        StockQuantity = mockProduct.Stock100,
                        IsActive = true
                    };
                }
            }
            return null;
        }
    }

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
            await PopulateSizesAsync(products);
            return products;
        }
        catch (SqlException)
        {
            var query = GetMockAllProducts().AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
            }
            if (categoryId.HasValue)
            {
                if (categoryId.Value == 1) query = query.Where(p => p.GenderType == "Men");
                else if (categoryId.Value == 2) query = query.Where(p => p.GenderType == "Women");
                else if (categoryId.Value == 3) query = query.Where(p => p.GenderType == "Unisex");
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

            var mocks = query.ToList();
            foreach (var p in mocks)
            {
                PopulateMockSizes(p);
            }

            if (sortBy == "PriceLowHigh")
            {
                return mocks.OrderBy(p => p.Price).ToList();
            }
            if (sortBy == "PriceHighLow")
            {
                return mocks.OrderByDescending(p => p.Price).ToList();
            }
            if (sortBy == "BestSellers")
            {
                return mocks.OrderByDescending(p => p.IsBestSeller).ToList();
            }
            
            return mocks.OrderByDescending(p => p.CreatedAt).ToList();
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

        try { p.NotesTop = reader["NotesTop"]?.ToString() ?? string.Empty; } catch { }
        try { p.NotesHeart = reader["NotesHeart"]?.ToString() ?? string.Empty; } catch { }
        try { p.NotesBase = reader["NotesBase"]?.ToString() ?? string.Empty; } catch { }
        try { p.Price = Convert.ToDecimal(reader["Price"]); } catch { p.Price = 999.00m; }
        try { p.Volume = reader["Volume"]?.ToString() ?? "50ml"; } catch { p.Volume = "50ml"; }
        try { p.StockQuantity = Convert.ToInt32(reader["StockQuantity"]); } catch { p.StockQuantity = 100; }

        return p;
    }
}
