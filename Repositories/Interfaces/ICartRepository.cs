using SeyaraPerfume.Models;

namespace SeyaraPerfume.Repositories.Interfaces;

public interface ICartRepository
{
    Task<IEnumerable<CartItem>> GetByUserIdAsync(int userId);
    Task<bool> AddItemAsync(CartItem item);
    Task<bool> UpdateQuantityAsync(int cartItemId, int quantity);
    Task<bool> RemoveItemAsync(int cartItemId);
    Task<bool> ClearCartAsync(int userId);
}
