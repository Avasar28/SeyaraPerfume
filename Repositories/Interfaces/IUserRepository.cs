using SeyaraPerfume.Models;

namespace SeyaraPerfume.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<bool> RegisterAsync(User user);
    Task<User?> ValidateUserAsync(string email, string passwordHash);
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task<IEnumerable<User>> GetAllCustomersAsync();
}
