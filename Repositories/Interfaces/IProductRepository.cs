using SeyaraPerfume.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SeyaraPerfume.Repositories.Interfaces;

public interface IProductRepository
{
    Task<IEnumerable<Product>> GetAllAsync();
    Task<IEnumerable<Product>> GetFeaturedAsync();
    Task<Product?> GetByIdAsync(int id);
    Task<IEnumerable<Product>> GetByCategoryIdAsync(int categoryId);
    Task<bool> AddAsync(Product product);
    Task<bool> UpdateAsync(Product product);
    Task<bool> DeleteAsync(int id);
    Task<ProductSize?> GetSizeByProductAndVolumeAsync(int productId, string sizeName);
    
    // Dynamic Filter Query for Product Listing Page
    Task<IEnumerable<Product>> GetFilteredProductsAsync(
        string? search, 
        int? categoryId, 
        string? gender, 
        decimal? minPrice, 
        decimal? maxPrice, 
        string? size, 
        string? sortBy);
}
