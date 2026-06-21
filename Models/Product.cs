using System;

namespace SeyaraPerfume.Models;

public class Product
{
    // Primary Key from Database
    public int ProductId { get; set; }
    
    // Bridge property for compatibility with earlier templates
    public int Id 
    { 
        get => ProductId; 
        set => ProductId = value; 
    }

    // Name columns mapping
    public string ProductName { get; set; } = string.Empty;
    public string Name 
    { 
        get => ProductName; 
        set => ProductName = value; 
    }

    public string Slug { get; set; } = string.Empty;
    public string InspiredBy { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    
    // Description columns mapping
    public string FullDescription { get; set; } = string.Empty;
    public string Description 
    { 
        get => FullDescription; 
        set => FullDescription = value; 
    }

    // Price is loaded dynamically from sizes or set as default baseline
    public decimal Price { get; set; } 
    public string ImageUrl { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string Volume { get; set; } = string.Empty;
    
    public string GenderType { get; set; } = string.Empty;
    public string ProductBadge { get; set; } = string.Empty;
    
    public bool IsFeatured { get; set; }
    public bool IsBestSeller { get; set; }
    public bool IsNewArrival { get; set; }
    
    public string OilConcentration { get; set; } = "30%";
    public string LongevityText { get; set; } = "8-12 Hours";
    
    // Project sillage and longevity metrics
    public double LongevityRating { get; set; }
    public double SillageRating { get; set; }
    
    // Notes fields mapping
    public string NotesTop { get; set; } = string.Empty;
    public string NotesHeart { get; set; } = string.Empty;
    public string NotesBase { get; set; } = string.Empty;
    
    public int StockQuantity { get; set; }
    
    // Size-wise pricing and stock levels
    public decimal Price50 { get; set; }
    public decimal OriginalPrice50 { get; set; }
    public int Stock50 { get; set; }
    public string Sku50 { get; set; } = string.Empty;

    public decimal Price100 { get; set; }
    public decimal OriginalPrice100 { get; set; }
    public int Stock100 { get; set; }
    public string Sku100 { get; set; } = string.Empty;
    
    public bool IsCrueltyFree { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string SeoTitle { get; set; } = string.Empty;
    public string SeoDescription { get; set; } = string.Empty;
    
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; } = false;
    
    // Date columns mapping
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt 
    { 
        get => CreatedDate; 
        set => CreatedDate = value; 
    }
    public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;
    
    public Category? Category { get; set; }
}
