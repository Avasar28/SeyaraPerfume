using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SeyaraPerfume.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SeyaraPerfume.Services;

/// <summary>
/// Database-backed settings service. Reads/writes to the SiteSettings table.
/// Syncs values into the static StoreSettings class for backward compatibility
/// with existing shipping/tax/COD logic throughout the application.
/// Auto-creates and seeds the SiteSettings table on first startup.
/// </summary>
public class SettingsService : ISettingsService
{
    private readonly string _connectionString;

    // In-memory cache — populated on startup and refreshed after every Save
    private Dictionary<string, string> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _initialized = false;

    // Default fallback values used when DB is unavailable or key is missing
    private static readonly Dictionary<string, string> Defaults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BrandName"]                = "Seyara",
        ["LogoUrl"]                  = "",
        ["FaviconUrl"]               = "",
        ["ContactEmail"]             = "support@seyaraperfume.com",
        ["ContactPhone"]             = "+91 70216 64088",
        ["WhatsAppNumber"]           = "+91 70216 64088",
        ["BusinessAddress"]          = "Plot No 40, Omkar Society, Surat, Gujarat 395004",
        ["InstagramUrl"]             = "https://instagram.com",
        ["FacebookUrl"]              = "https://facebook.com",
        ["TwitterUrl"]               = "https://twitter.com",
        ["YouTubeUrl"]               = "",
        ["RazorpayKeyId"]            = "",
        ["RazorpayKeySecret"]        = "",
        ["IsCodEnabled"]             = "true",
        ["SmtpHost"]                 = "smtp.gmail.com",
        ["SmtpPort"]                 = "587",
        ["SmtpUsername"]             = "",
        ["SmtpPassword"]             = "",
        ["SmtpFromEmail"]            = "noreply@seyaraperfume.com",
        ["SmtpFromName"]             = "Seyara Perfume",
        ["AdminEmail"]               = "admin@seyaraperfume.com",
        ["SmtpEnableSsl"]            = "true",
        ["ShippingCharge"]           = "100",
        ["FreeShippingMinAmount"]    = "1000",
        ["TaxPercentage"]            = "18",
        ["DeliveryEstimateMessage"]  = "Delivery in 3-5 business days",
        ["LowStockThreshold"]        = "20",
        ["HomeBannerTitle"]          = "The Art of Luxury Scent",
        ["HomeBannerSubtitle"]       = "Complimentary Shipping & Samples on All Orders | 30% Extrait de Parfum Concentration",
        ["FooterTagline"]            = "Seyara crafts luxury-inspired extrait de parfum with 30% concentration of natural perfume oils.",
    };

    public SettingsService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        // Eagerly initialize (fire and forget — handled gracefully)
        _ = InitializeAsync();
    }

    // ─── PUBLIC INTERFACE ─────────────────────────────────────────────────────

    public async Task<string?> GetAsync(string key)
    {
        await EnsureInitializedAsync();
        return _cache.TryGetValue(key, out var val) ? val : Defaults.GetValueOrDefault(key);
    }

    public async Task<Dictionary<string, string>> GetAllAsync()
    {
        await EnsureInitializedAsync();
        // Merge defaults under cache (defaults fill any missing keys)
        var merged = new Dictionary<string, string>(Defaults, StringComparer.OrdinalIgnoreCase);
        foreach (var kv in _cache)
            merged[kv.Key] = kv.Value;
        return merged;
    }

    public async Task<SiteSettingsViewModel> GetViewModelAsync()
    {
        var all = await GetAllAsync();
        string Get(string key) => all.TryGetValue(key, out var v) ? v : (Defaults.GetValueOrDefault(key) ?? "");

        return new SiteSettingsViewModel
        {
            BrandName               = Get("BrandName"),
            LogoUrl                 = Get("LogoUrl"),
            FaviconUrl              = Get("FaviconUrl"),
            ContactEmail            = Get("ContactEmail"),
            ContactPhone            = Get("ContactPhone"),
            WhatsAppNumber          = Get("WhatsAppNumber"),
            BusinessAddress         = Get("BusinessAddress"),
            InstagramUrl            = Get("InstagramUrl"),
            FacebookUrl             = Get("FacebookUrl"),
            TwitterUrl              = Get("TwitterUrl"),
            YouTubeUrl              = Get("YouTubeUrl"),
            RazorpayKeyId           = Get("RazorpayKeyId"),
            RazorpayKeySecret       = Get("RazorpayKeySecret"),
            IsCodEnabled            = ParseBool(Get("IsCodEnabled"), true),
            SmtpHost                = Get("SmtpHost"),
            SmtpPort                = ParseInt(Get("SmtpPort"), 587),
            SmtpUsername            = Get("SmtpUsername"),
            SmtpPassword            = Get("SmtpPassword"),
            SmtpFromEmail           = Get("SmtpFromEmail"),
            SmtpFromName            = Get("SmtpFromName"),
            AdminEmail              = Get("AdminEmail"),
            SmtpEnableSsl           = ParseBool(Get("SmtpEnableSsl"), true),
            ShippingCharge          = ParseDecimal(Get("ShippingCharge"), 100m),
            FreeShippingMinAmount   = ParseDecimal(Get("FreeShippingMinAmount"), 1000m),
            TaxPercentage           = ParseDecimal(Get("TaxPercentage"), 18m),
            DeliveryEstimateMessage = Get("DeliveryEstimateMessage"),
            LowStockThreshold       = ParseInt(Get("LowStockThreshold"), 20),
            HomeBannerTitle         = Get("HomeBannerTitle"),
            HomeBannerSubtitle      = Get("HomeBannerSubtitle"),
            FooterTagline           = Get("FooterTagline"),
        };
    }

    public async Task SaveAsync(SiteSettingsViewModel model)
    {
        var rows = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BrandName"]               = model.BrandName ?? "Seyara",
            ["LogoUrl"]                 = model.LogoUrl ?? "",
            ["FaviconUrl"]              = model.FaviconUrl ?? "",
            ["ContactEmail"]            = model.ContactEmail ?? "",
            ["ContactPhone"]            = model.ContactPhone ?? "",
            ["WhatsAppNumber"]          = model.WhatsAppNumber ?? "",
            ["BusinessAddress"]         = model.BusinessAddress ?? "",
            ["InstagramUrl"]            = model.InstagramUrl ?? "",
            ["FacebookUrl"]             = model.FacebookUrl ?? "",
            ["TwitterUrl"]              = model.TwitterUrl ?? "",
            ["YouTubeUrl"]              = model.YouTubeUrl ?? "",
            ["RazorpayKeyId"]           = model.RazorpayKeyId ?? "",
            ["RazorpayKeySecret"]       = model.RazorpayKeySecret ?? "",
            ["IsCodEnabled"]            = model.IsCodEnabled ? "true" : "false",
            ["SmtpHost"]                = model.SmtpHost ?? "",
            ["SmtpPort"]                = model.SmtpPort.ToString(),
            ["SmtpUsername"]            = model.SmtpUsername ?? "",
            ["SmtpPassword"]            = model.SmtpPassword ?? "",
            ["SmtpFromEmail"]           = model.SmtpFromEmail ?? "",
            ["SmtpFromName"]            = model.SmtpFromName ?? "",
            ["AdminEmail"]              = model.AdminEmail ?? "",
            ["SmtpEnableSsl"]           = model.SmtpEnableSsl ? "true" : "false",
            ["ShippingCharge"]          = model.ShippingCharge.ToString("F2"),
            ["FreeShippingMinAmount"]   = model.FreeShippingMinAmount.ToString("F2"),
            ["TaxPercentage"]           = model.TaxPercentage.ToString("F2"),
            ["DeliveryEstimateMessage"] = model.DeliveryEstimateMessage ?? "",
            ["LowStockThreshold"]       = model.LowStockThreshold.ToString(),
            ["HomeBannerTitle"]         = model.HomeBannerTitle ?? "",
            ["HomeBannerSubtitle"]      = model.HomeBannerSubtitle ?? "",
            ["FooterTagline"]           = model.FooterTagline ?? "",
        };

        try
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            foreach (var kv in rows)
            {
                using var cmd = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM SiteSettings WHERE SettingKey = @Key)
                        UPDATE SiteSettings SET SettingValue = @Val, UpdatedDate = GETDATE() WHERE SettingKey = @Key
                    ELSE
                        INSERT INTO SiteSettings (SettingKey, SettingValue, SettingGroup) VALUES (@Key, @Val, @Group)", conn);
                cmd.Parameters.AddWithValue("@Key", kv.Key);
                cmd.Parameters.AddWithValue("@Val", (object?)kv.Value ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Group", GetGroup(kv.Key));
                await cmd.ExecuteNonQueryAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SettingsService.SaveAsync DB error: {ex.Message}. Falling back to in-memory cache.");
        }

        // Always update the in-memory cache regardless of DB success
        await _lock.WaitAsync();
        try { _cache = new Dictionary<string, string>(rows, StringComparer.OrdinalIgnoreCase); }
        finally { _lock.Release(); }

        // Sync static StoreSettings for backward compatibility
        SyncStoreSettings(rows);
    }

    public async Task ReloadAsync()
    {
        await _lock.WaitAsync();
        try { _initialized = false; }
        finally { _lock.Release(); }
        await InitializeAsync();
    }

    // ─── PRIVATE HELPERS ──────────────────────────────────────────────────────

    private async Task EnsureInitializedAsync()
    {
        if (_initialized) return;
        await InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_initialized) return;

            await EnsureTableExistsAsync();
            var loaded = await LoadFromDatabaseAsync();

            _cache = loaded;
            _initialized = true;

            // Sync static helper classes
            SyncStoreSettings(loaded);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SettingsService.InitializeAsync error: {ex.Message}. Using in-memory defaults.");
            _cache = new Dictionary<string, string>(Defaults, StringComparer.OrdinalIgnoreCase);
            _initialized = true;
            SyncStoreSettings(_cache);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task EnsureTableExistsAsync()
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        // Create table if missing
        var createCmd = new SqlCommand(@"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'SiteSettings') AND type = N'U')
            BEGIN
                CREATE TABLE SiteSettings (
                    SettingId    INT IDENTITY(1,1) PRIMARY KEY,
                    SettingKey   NVARCHAR(100) NOT NULL UNIQUE,
                    SettingValue NVARCHAR(MAX) NULL,
                    SettingGroup NVARCHAR(50)  NOT NULL DEFAULT 'General',
                    UpdatedDate  DATETIME      NOT NULL DEFAULT GETDATE()
                );
            END", conn);
        await createCmd.ExecuteNonQueryAsync();

        // Seed defaults if rows don't exist
        foreach (var kv in Defaults)
        {
            using var seedCmd = new SqlCommand(@"
                IF NOT EXISTS (SELECT 1 FROM SiteSettings WHERE SettingKey = @Key)
                    INSERT INTO SiteSettings (SettingKey, SettingValue, SettingGroup)
                    VALUES (@Key, @Val, @Group)", conn);
            seedCmd.Parameters.AddWithValue("@Key", kv.Key);
            seedCmd.Parameters.AddWithValue("@Val", (object?)kv.Value ?? DBNull.Value);
            seedCmd.Parameters.AddWithValue("@Group", GetGroup(kv.Key));
            await seedCmd.ExecuteNonQueryAsync();
        }
    }

    private async Task<Dictionary<string, string>> LoadFromDatabaseAsync()
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        using var cmd = new SqlCommand("SELECT SettingKey, SettingValue FROM SiteSettings", conn);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var key = reader["SettingKey"]?.ToString() ?? string.Empty;
            var val = reader["SettingValue"]?.ToString() ?? string.Empty;
            if (!string.IsNullOrEmpty(key))
                dict[key] = val;
        }
        return dict;
    }

    private static void SyncStoreSettings(Dictionary<string, string> settings)
    {
        try
        {
            if (settings.TryGetValue("ShippingCharge", out var sc))
                SeyaraPerfume.Helpers.StoreSettings.ShippingCharge = ParseDecimal(sc, 100m);
            if (settings.TryGetValue("FreeShippingMinAmount", out var fsm))
                SeyaraPerfume.Helpers.StoreSettings.FreeShippingMinAmount = ParseDecimal(fsm, 1000m);
            if (settings.TryGetValue("TaxPercentage", out var tp))
                SeyaraPerfume.Helpers.StoreSettings.TaxPercentage = ParseDecimal(tp, 18m);
            if (settings.TryGetValue("IsCodEnabled", out var cod))
                SeyaraPerfume.Helpers.StoreSettings.IsCodEnabled = ParseBool(cod, true);
            if (settings.TryGetValue("DeliveryEstimateMessage", out var dem))
                SeyaraPerfume.Helpers.StoreSettings.DeliveryEstimateMessage = dem;
            if (settings.TryGetValue("LowStockThreshold", out var lst))
                SeyaraPerfume.Helpers.StoreSettings.LowStockThreshold = ParseInt(lst, 20);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SettingsService.SyncStoreSettings error: {ex.Message}");
        }
    }

    private static string GetGroup(string key) => key switch
    {
        "BrandName" or "LogoUrl" or "FaviconUrl"
            => "Branding",
        "ContactEmail" or "ContactPhone" or "WhatsAppNumber" or "BusinessAddress"
            or "InstagramUrl" or "FacebookUrl" or "TwitterUrl" or "YouTubeUrl"
            => "Contact",
        "RazorpayKeyId" or "RazorpayKeySecret" or "IsCodEnabled"
            => "Payment",
        "SmtpHost" or "SmtpPort" or "SmtpUsername" or "SmtpPassword"
            or "SmtpFromEmail" or "SmtpFromName" or "AdminEmail" or "SmtpEnableSsl"
            => "Email",
        "ShippingCharge" or "FreeShippingMinAmount" or "TaxPercentage"
            or "DeliveryEstimateMessage" or "LowStockThreshold"
            => "Shipping",
        "HomeBannerTitle" or "HomeBannerSubtitle" or "FooterTagline"
            => "Content",
        _ => "General"
    };

    private static bool ParseBool(string? val, bool fallback) =>
        val is null ? fallback : val.Trim().ToLower() is "true" or "1" or "yes";

    private static decimal ParseDecimal(string? val, decimal fallback) =>
        decimal.TryParse(val, out var d) ? d : fallback;

    private static int ParseInt(string? val, int fallback) =>
        int.TryParse(val, out var i) ? i : fallback;
}
