namespace SeyaraPerfume.Models;

public class SiteSetting
{
    public int SettingId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string? SettingValue { get; set; }
    public string SettingGroup { get; set; } = "General";
    public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;
}
