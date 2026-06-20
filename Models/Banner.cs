namespace SeyaraPerfume.Models;

public class Banner
{
    public int BannerId { get; set; }
    public int Id 
    { 
        get => BannerId; 
        set => BannerId = value; 
    }

    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public string Position { get; set; } = "HomeHero"; // HomeHero, CollectionPromo
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
