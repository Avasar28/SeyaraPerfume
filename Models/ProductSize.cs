using System;

namespace SeyaraPerfume.Models;

public class ProductSize
{
    public int ProductSizeId { get; set; }
    public int ProductId { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal SalePrice { get; set; }
    public decimal DiscountPercentage { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}
