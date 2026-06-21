using System.ComponentModel.DataAnnotations;

namespace SeyaraPerfume.ViewModels;

/// <summary>
/// Strongly-typed view model for the admin Settings page.
/// Groups all site-wide configuration into logical sections.
/// </summary>
public class SiteSettingsViewModel
{
    // ─── BRANDING ────────────────────────────────────────────────────────────
    [Display(Name = "Brand Name")]
    public string BrandName { get; set; } = "Seyara";

    [Display(Name = "Logo URL")]
    public string? LogoUrl { get; set; }

    [Display(Name = "Favicon URL")]
    public string? FaviconUrl { get; set; }

    // ─── CONTACT & SOCIAL ────────────────────────────────────────────────────
    [Display(Name = "Contact Email")]
    [EmailAddress]
    public string ContactEmail { get; set; } = "support@seyaraperfume.com";

    [Display(Name = "Contact Phone")]
    public string ContactPhone { get; set; } = "+91 70216 64088";

    [Display(Name = "WhatsApp Number")]
    public string? WhatsAppNumber { get; set; }

    [Display(Name = "Business Address")]
    public string BusinessAddress { get; set; } = "Plot No 40, Omkar Society, Surat, Gujarat 395004";

    [Display(Name = "Instagram URL")]
    public string? InstagramUrl { get; set; }

    [Display(Name = "Facebook URL")]
    public string? FacebookUrl { get; set; }

    [Display(Name = "Twitter / X URL")]
    public string? TwitterUrl { get; set; }

    [Display(Name = "YouTube URL")]
    public string? YouTubeUrl { get; set; }

    // ─── PAYMENT / RAZORPAY ──────────────────────────────────────────────────
    [Display(Name = "Razorpay Key ID")]
    public string? RazorpayKeyId { get; set; }

    [Display(Name = "Razorpay Key Secret")]
    public string? RazorpayKeySecret { get; set; }

    [Display(Name = "Cash on Delivery Enabled")]
    public bool IsCodEnabled { get; set; } = true;

    // ─── SMTP / EMAIL ────────────────────────────────────────────────────────
    [Display(Name = "SMTP Host")]
    public string SmtpHost { get; set; } = "smtp.gmail.com";

    [Display(Name = "SMTP Port")]
    [Range(1, 65535)]
    public int SmtpPort { get; set; } = 587;

    [Display(Name = "SMTP Username")]
    public string? SmtpUsername { get; set; }

    [Display(Name = "SMTP Password")]
    public string? SmtpPassword { get; set; }

    [Display(Name = "From Email")]
    [EmailAddress]
    public string? SmtpFromEmail { get; set; }

    [Display(Name = "From Name")]
    public string SmtpFromName { get; set; } = "Seyara Perfume";

    [Display(Name = "Admin Email")]
    [EmailAddress]
    public string? AdminEmail { get; set; }

    [Display(Name = "Enable SSL")]
    public bool SmtpEnableSsl { get; set; } = true;

    // ─── SHIPPING & TAX ──────────────────────────────────────────────────────
    [Display(Name = "Shipping Charge (₹)")]
    [Range(0, 10000)]
    public decimal ShippingCharge { get; set; } = 100.00m;

    [Display(Name = "Free Shipping Above (₹)")]
    [Range(0, 100000)]
    public decimal FreeShippingMinAmount { get; set; } = 1000.00m;

    [Display(Name = "Tax / GST Percentage (%)")]
    [Range(0, 100)]
    public decimal TaxPercentage { get; set; } = 18.00m;

    [Display(Name = "Delivery Estimate Message")]
    public string DeliveryEstimateMessage { get; set; } = "Delivery in 3-5 business days";

    [Display(Name = "Low Stock Threshold")]
    [Range(0, 10000)]
    public int LowStockThreshold { get; set; } = 20;

    // ─── CONTENT ─────────────────────────────────────────────────────────────
    [Display(Name = "Homepage Banner Title")]
    public string HomeBannerTitle { get; set; } = "The Art of Luxury Scent";

    [Display(Name = "Homepage Banner Subtitle / Announcement Bar")]
    public string HomeBannerSubtitle { get; set; } = "Complimentary Shipping & Samples on All Orders | 30% Extrait de Parfum Concentration";

    [Display(Name = "Footer Tagline")]
    public string FooterTagline { get; set; } = "Seyara crafts luxury-inspired extrait de parfum with 30% concentration of natural perfume oils.";
}
