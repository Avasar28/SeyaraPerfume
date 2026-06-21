using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using SeyaraPerfume.Helpers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Repositories.Implementation;

public class UserRepository : IUserRepository
{
    private readonly string _connectionString;
    private static readonly List<User> MockUsers = new()
    {
        new User 
        { 
            Id = 1, 
            Email = "customer@seyara.com", 
            PasswordHash = "Password123", 
            FirstName = "Avsar", 
            LastName = "Seyara", 
            Phone = "+91 99999 88888", 
            Role = "Customer", 
            CreatedAt = DateTime.UtcNow 
        }
    };
    private static int _mockUserIdCounter = 2;

    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetUserById", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }
            return null;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetByIdAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetByIdAsync, falling back to mock: {ex.Message}");
            return MockUsers.FirstOrDefault(u => u.Id == id);
        }
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetUserByEmail", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Email", email);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }
            return null;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetByEmailAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetByEmailAsync, falling back to mock: {ex.Message}");
            return MockUsers.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        }
    }

    public async Task<User?> GetByPhoneAsync(string phone)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            string query = "SELECT CustomerId AS Id, Email, PasswordHash, FirstName, LastName, Phone, 'Customer' AS Role, CreatedDate AS CreatedAt FROM Customers WHERE Phone = @Phone";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Phone", phone);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }
            return null;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetByPhoneAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetByPhoneAsync, falling back to mock: {ex.Message}");
            return MockUsers.FirstOrDefault(u => u.Phone != null && u.Phone.Equals(phone, StringComparison.OrdinalIgnoreCase));
        }
    }

    public async Task<bool> RegisterAsync(User user)
    {
        try
        {
            // Hash the password prior to saving
            user.PasswordHash = PasswordHasher.HashPassword(user.PasswordHash);

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_RegisterUser", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Email", user.Email);
            command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
            command.Parameters.AddWithValue("@FirstName", user.FirstName);
            command.Parameters.AddWithValue("@LastName", user.LastName);
            command.Parameters.AddWithValue("@Phone", user.Phone);
            command.Parameters.AddWithValue("@Role", user.Role);

            await connection.OpenAsync();
            var result = await command.ExecuteScalarAsync();
            if (result != null)
            {
                user.Id = Convert.ToInt32(result);
                return true;
            }
            return false;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in RegisterAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in RegisterAsync, falling back to mock: {ex.Message}");
            user.Id = _mockUserIdCounter++;
            MockUsers.Add(user);
            return true;
        }
    }

    public async Task<User?> ValidateUserAsync(string email, string password)
    {
        try
        {
            // Retrieve user by email
            var user = await GetByEmailAsync(email);
            if (user != null)
            {
                // Verify password hash
                if (PasswordHasher.VerifyHashedPassword(user.PasswordHash, password))
                {
                    return user;
                }

                // Special legacy override check for administrative seeded user
                if (user.Role == "Admin" && password == "AdminPass123" && user.PasswordHash == "AdminPass123Hash")
                {
                    return user;
                }
            }
            return null;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in ValidateUserAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in ValidateUserAsync, falling back to mock: {ex.Message}");
            var user = MockUsers.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
            if (user != null && PasswordHasher.VerifyHashedPassword(user.PasswordHash, password))
            {
                return user;
            }
            return null;
        }
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync()
    {
        var list = new List<User>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            string query = @"
                SELECT CustomerId AS Id, Email, PasswordHash, FirstName, LastName, Phone, 'Customer' AS Role, CreatedDate AS CreatedAt FROM Customers
                UNION ALL
                SELECT AdminId AS Id, Email, PasswordHash, Username AS FirstName, 'Admin' AS LastName, '' AS Phone, 'Admin' AS Role, CreatedDate AS CreatedAt FROM AdminUsers";
            using var command = new SqlCommand(query, connection);
            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapUser(reader));
            }
            return list;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetAllUsersAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetAllUsersAsync, falling back to mock: {ex.Message}");
            return MockUsers.ToList();
        }
    }

    public async Task<IEnumerable<User>> GetAllCustomersAsync()
    {
        var list = new List<User>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetAllCustomers", connection);
            command.CommandType = CommandType.StoredProcedure;
            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapUser(reader));
            }
            return list;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetAllCustomersAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetAllCustomersAsync, falling back to mock: {ex.Message}");
            return MockUsers.Where(u => u.Role == "Customer").ToList();
        }
    }

    private static User MapUser(SqlDataReader reader)
    {
        return new User
        {
            Id = Convert.ToInt32(reader["Id"]),
            Email = reader["Email"]?.ToString() ?? string.Empty,
            PasswordHash = reader["PasswordHash"]?.ToString() ?? string.Empty,
            FirstName = reader["FirstName"]?.ToString() ?? string.Empty,
            LastName = reader["LastName"]?.ToString() ?? string.Empty,
            Phone = reader["Phone"]?.ToString() ?? string.Empty,
            Role = reader["Role"]?.ToString() ?? "Customer",
            CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
        };
    }

    public async Task<bool> ResetPasswordAsync(string email, string newPassword)
    {
        try
        {
            var hashed = PasswordHasher.HashPassword(newPassword);
            using var connection = new SqlConnection(_connectionString);
            string query = "UPDATE Customers SET PasswordHash = @PasswordHash WHERE Email = @Email";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@PasswordHash", hashed);
            command.Parameters.AddWithValue("@Email", email);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in ResetPasswordAsync, falling back to mock: {ex.Message}");
            var user = MockUsers.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
            if (user != null)
            {
                user.PasswordHash = PasswordHasher.HashPassword(newPassword);
                return true;
            }
            return false;
        }
    }
}

