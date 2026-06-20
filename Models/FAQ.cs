namespace SeyaraPerfume.Models;

public class FAQ
{
    public int FaqId { get; set; }
    
    public int Id
    {
        get => FaqId;
        set => FaqId = value;
    }
    
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
