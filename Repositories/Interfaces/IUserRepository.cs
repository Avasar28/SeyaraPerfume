using SeyaraPerfume.Models;

namespace SeyaraPerfume.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByPhoneAsync(string phone);
    Task<bool> RegisterAsync(User user);
    Task<User?> ValidateUserAsync(string email, string passwordHash);
    Task<bool> ResetPasswordAsync(string email, string newPassword);
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task<IEnumerable<User>> GetAllCustomersAsync();

}

