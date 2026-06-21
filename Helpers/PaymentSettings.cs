namespace SeyaraPerfume.Helpers;

public static class PaymentSettings
{
    public static bool IsCodEnabled 
    { 
        get => StoreSettings.IsCodEnabled; 
        set => StoreSettings.IsCodEnabled = value; 
    }
}
