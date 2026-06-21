namespace SeyaraPerfume.Helpers;

public static class StoreSettings
{
    public static bool IsCodEnabled { get; set; } = true;
    public static decimal ShippingCharge { get; set; } = 100.00m;
    public static decimal FreeShippingMinAmount { get; set; } = 1000.00m;
    public static decimal TaxPercentage { get; set; } = 18.00m; // Default 18% GST
    public static string DeliveryEstimateMessage { get; set; } = "Delivery in 3-5 business days";
    public static int LowStockThreshold { get; set; } = 20; // Default low stock threshold
}
