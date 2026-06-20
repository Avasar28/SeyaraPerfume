using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SeyaraPerfume.Models;
using SeyaraPerfume.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SeyaraPerfume.Repositories.Implementation;

public class CartRepository : ICartRepository
{
    private readonly string _connectionString;
    private static readonly List<CartItem> MockCartItems = new();
    private static int _mockCartItemIdCounter = 1;

    public CartRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    public async Task<IEnumerable<CartItem>> GetByUserIdAsync(int userId)
    {
        var items = new List<CartItem>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetCartByUserId", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@UserId", userId);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new CartItem
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    UserId = Convert.ToInt32(reader["UserId"]),
                    ProductId = Convert.ToInt32(reader["ProductId"]),
                    Quantity = Convert.ToInt32(reader["Quantity"]),
                    SelectedVolume = reader["SelectedVolume"]?.ToString() ?? string.Empty,
                    AddedAt = Convert.ToDateTime(reader["AddedAt"]),
                    Product = new Product
                    {
                        Id = Convert.ToInt32(reader["ProductId"]),
                        Name = reader["ProductName"]?.ToString() ?? string.Empty,
                        Price = Convert.ToDecimal(reader["Price"]),
                        ImageUrl = reader["ImageUrl"]?.ToString() ?? string.Empty,
                        Volume = reader["SelectedVolume"]?.ToString() ?? string.Empty
                    }
                };
                items.Add(item);
            }
        }
        catch (Exception)
        {
            var list = MockCartItems.Where(i => i.UserId == userId).ToList();
            foreach (var item in list)
            {
                if (item.Product == null)
                {
                    item.Product = GetMockProduct(item.ProductId, item.SelectedVolume);
                }
            }
            return list;
        }
        return items;
    }

    public async Task<bool> AddItemAsync(CartItem item)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_AddCartItem", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@UserId", item.UserId);
            command.Parameters.AddWithValue("@ProductId", item.ProductId);
            command.Parameters.AddWithValue("@Quantity", item.Quantity);
            command.Parameters.AddWithValue("@SelectedVolume", item.SelectedVolume);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (Exception)
        {
            var existing = MockCartItems.FirstOrDefault(i => i.UserId == item.UserId && i.ProductId == item.ProductId && i.SelectedVolume == item.SelectedVolume);
            if (existing != null)
            {
                existing.Quantity += item.Quantity;
            }
            else
            {
                item.Id = _mockCartItemIdCounter++;
                MockCartItems.Add(item);
            }
            return true;
        }
    }

    public async Task<bool> UpdateQuantityAsync(int cartItemId, int quantity)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_UpdateCartItemQuantity", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@CartItemId", cartItemId);
            command.Parameters.AddWithValue("@Quantity", quantity);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (Exception)
        {
            var existing = MockCartItems.FirstOrDefault(i => i.Id == cartItemId);
            if (existing != null)
            {
                existing.Quantity = quantity;
                return true;
            }
            return false;
        }
    }

    public async Task<bool> RemoveItemAsync(int cartItemId)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_RemoveCartItem", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@CartItemId", cartItemId);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (Exception)
        {
            var existing = MockCartItems.FirstOrDefault(i => i.Id == cartItemId);
            if (existing != null)
            {
                MockCartItems.Remove(existing);
                return true;
            }
            return false;
        }
    }

    public async Task<bool> ClearCartAsync(int userId)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_ClearCart", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@UserId", userId);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (Exception)
        {
            MockCartItems.RemoveAll(i => i.UserId == userId);
            return true;
        }
    }

    private static Product GetMockProduct(int id, string size)
    {
        string name = id switch
        {
            1 => "Seyara Azure Oud",
            2 => "Seyara Santal Breeze",
            3 => "Seyara Rose Nectar",
            4 => "Seyara Saffron Dusk",
            5 => "Seyara Citrus Bloom",
            _ => "Seyara Signature Scent"
        };
        decimal price = id switch
        {
            1 => size == "100ml" ? 1999.00m : 1199.00m,
            2 => size == "100ml" ? 1799.00m : 1099.00m,
            3 => size == "100ml" ? 1599.00m : 999.00m,
            4 => size == "100ml" ? 2199.00m : 1299.00m,
            5 => size == "100ml" ? 1399.00m : 899.00m,
            _ => 999.00m
        };
        string img = id switch
        {
            1 => "/images/products/azure-oud-1.jpg",
            2 => "/images/products/santal-breeze-1.jpg",
            3 => "/images/products/rose-nectar-1.jpg",
            4 => "/images/products/saffron-dusk-1.jpg",
            5 => "/images/products/citrus-bloom-1.jpg",
            _ => "/images/products/placeholder.jpg"
        };
        return new Product
        {
            Id = id,
            Name = name,
            Price = price,
            ImageUrl = img,
            Volume = size
        };
    }
}
