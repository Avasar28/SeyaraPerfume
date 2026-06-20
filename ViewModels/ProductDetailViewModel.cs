using SeyaraPerfume.Models;

namespace SeyaraPerfume.ViewModels;

public class ProductDetailViewModel
{
    public Product Product { get; set; } = new();
    public IEnumerable<Product> RelatedProducts { get; set; } = new List<Product>();
}
