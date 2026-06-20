namespace SeyaraPerfume.Models;

public class CartItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string SelectedVolume { get; set; } = string.Empty; // e.g., "50ml", "100ml"
    public DateTime AddedAt { get; set; }
    
    public Product? Product { get; set; }
}
