using System;

namespace SeyaraPerfume.Models;

public class Coupon
{
    public int CouponId { get; set; }
    public int Id 
    { 
        get => CouponId; 
        set => CouponId = value; 
    }

    public string CouponCode { get; set; } = string.Empty;
    public string DiscountType { get; set; } = "Percentage"; // Percentage, FixedAmount
    public decimal DiscountValue { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime EndDate { get; set; } = DateTime.UtcNow.AddYears(1);
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
}
