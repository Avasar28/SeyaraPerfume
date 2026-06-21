using SeyaraPerfume.Models;

namespace SeyaraPerfume.ViewModels;

public class CartViewModel
{
    public IEnumerable<CartItem> Items { get; set; } = new List<CartItem>();
    public decimal TotalAmount { get; set; }
    public decimal TaxAmount { get; set; }
}
