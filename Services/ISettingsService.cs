using SeyaraPerfume.ViewModels;

namespace SeyaraPerfume.Services;

/// <summary>
/// Contract for reading and persisting site-wide settings stored in the SiteSettings database table.
/// </summary>
public interface ISettingsService
{
    /// <summary>Gets the value for a single setting key. Returns null if not found.</summary>
    Task<string?> GetAsync(string key);

    /// <summary>Gets all settings as a flat dictionary keyed by SettingKey.</summary>
    Task<Dictionary<string, string>> GetAllAsync();

    /// <summary>Hydrates and returns a fully populated SiteSettingsViewModel.</summary>
    Task<SiteSettingsViewModel> GetViewModelAsync();

    /// <summary>Persists all values from the view model to the SiteSettings table.</summary>
    Task SaveAsync(SiteSettingsViewModel model);

    /// <summary>
    /// Forces a reload from the database and re-syncs the StoreSettings static class.
    /// Called after SaveAsync to ensure all in-flight requests use fresh values.
    /// </summary>
    Task ReloadAsync();
}
