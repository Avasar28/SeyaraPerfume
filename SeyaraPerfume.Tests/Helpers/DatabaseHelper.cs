using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Helpers
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> GetOrderCountAsync()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Orders", conn);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<string> GetLatestOrderNumberAsync()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT TOP 1 OrderNumber FROM Orders ORDER BY OrderId DESC", conn);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task<int> GetStockQuantityAsync(int productId, string sizeName)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT StockQuantity FROM ProductSizes WHERE ProductId = @ProductId AND SizeName = @SizeName", conn);
            cmd.Parameters.AddWithValue("@ProductId", productId);
            cmd.Parameters.AddWithValue("@SizeName", sizeName);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task SetStockQuantityAsync(int productId, string sizeName, int quantity)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("UPDATE ProductSizes SET StockQuantity = @StockQuantity WHERE ProductId = @ProductId AND SizeName = @SizeName", conn);
            cmd.Parameters.AddWithValue("@ProductId", productId);
            cmd.Parameters.AddWithValue("@SizeName", sizeName);
            cmd.Parameters.AddWithValue("@StockQuantity", quantity);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> GetCustomerCountAsync()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Customers", conn);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<int> GetLatestOrderIdAsync()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT TOP 1 OrderId FROM Orders ORDER BY OrderId DESC", conn);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<string> GetOrderStatusAsync(int orderId)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT Status FROM Orders WHERE OrderId = @OrderId", conn);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task<string> GetPaymentStatusAsync(int orderId)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT PaymentStatus FROM Orders WHERE OrderId = @OrderId", conn);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task ClearCartForUserAsync(string email)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            // Stored procedure is safer if it exists, otherwise manual SQL is used
            using var cmd = new SqlCommand(@"
                DECLARE @CustomerId INT;
                SELECT @CustomerId = CustomerId FROM Customers WHERE Email = @Email;
                IF @CustomerId IS NOT NULL
                BEGIN
                    DELETE FROM CartItems 
                    WHERE CartId = (SELECT CartId FROM Cart WHERE CustomerId = @CustomerId);
                END", conn);
            cmd.Parameters.AddWithValue("@Email", email);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateOrderStatusDirectAsync(int orderId, string status)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("sp_UpdateOrderStatus", conn);
            cmd.CommandType = System.Data.CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            cmd.Parameters.AddWithValue("@Status", status);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> GetOrderItemCountAsync(int orderId)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM OrderItems WHERE OrderId = @OrderId", conn);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<int> GetCartItemCountAsync(string email)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                SELECT COUNT(*) FROM CartItems 
                WHERE CartId = (
                    SELECT CartId FROM Cart 
                    WHERE CustomerId = (
                        SELECT CustomerId FROM Customers WHERE Email = @Email
                    )
                )", conn);
            cmd.Parameters.AddWithValue("@Email", email);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<int> GetOrderCountForUserAsync(string email)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                SELECT COUNT(*) FROM Orders 
                WHERE CustomerId = (SELECT CustomerId FROM Customers WHERE Email = @Email)", conn);
            cmd.Parameters.AddWithValue("@Email", email);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<string> GetOrderStatusByOrderNumberAsync(string orderNumber)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT Status FROM Orders WHERE OrderNumber = @OrderNumber", conn);
            cmd.Parameters.AddWithValue("@OrderNumber", orderNumber);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task<int> GetOrderIdByOrderNumberAsync(string orderNumber)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT OrderId FROM Orders WHERE OrderNumber = @OrderNumber", conn);
            cmd.Parameters.AddWithValue("@OrderNumber", orderNumber);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<int> GetProductCountAsync()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Products WHERE IsDeleted = 0", conn);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<string> GetLatestCustomerEmailAsync()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT TOP 1 Email FROM Customers ORDER BY CustomerId DESC", conn);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task DeleteProductByNameAsync(string name)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM Products WHERE ProductName = @Name", conn);
            cmd.Parameters.AddWithValue("@Name", name);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> GetProductExistsByNameAsync(string name)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Products WHERE ProductName = @Name AND IsDeleted = 0", conn);
            cmd.Parameters.AddWithValue("@Name", name);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }

        public async Task<bool> GetProductIsFeaturedByNameAsync(string name)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT IsFeatured FROM Products WHERE ProductName = @Name", conn);
            cmd.Parameters.AddWithValue("@Name", name);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToBoolean(result);
        }

        public async Task<string> GetProductImageUrlByNameAsync(string name)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT ImageUrl FROM Products WHERE ProductName = @Name", conn);
            cmd.Parameters.AddWithValue("@Name", name);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task<decimal> GetProductPriceByNameAsync(string name)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(@"
                SELECT TOP 1 SalePrice 
                FROM ProductSizes ps 
                INNER JOIN Products p ON ps.ProductId = p.ProductId 
                WHERE p.ProductName = @Name", conn);
            cmd.Parameters.AddWithValue("@Name", name);
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result != null ? Convert.ToDecimal(result) : 0m;
        }

        public async Task DeleteCustomerByEmailAsync(string email)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();
            try
            {
                using var getCustCmd = new SqlCommand("SELECT CustomerId FROM Customers WHERE Email = @Email", conn, transaction);
                getCustCmd.Parameters.AddWithValue("@Email", email);
                var custIdObj = await getCustCmd.ExecuteScalarAsync();
                if (custIdObj != null)
                {
                    int customerId = Convert.ToInt32(custIdObj);

                    using var delCartItemsCmd = new SqlCommand(@"
                        DELETE FROM CartItems WHERE CartId IN (SELECT CartId FROM Cart WHERE CustomerId = @CustomerId)", conn, transaction);
                    delCartItemsCmd.Parameters.AddWithValue("@CustomerId", customerId);
                    await delCartItemsCmd.ExecuteNonQueryAsync();

                    using var delCartCmd = new SqlCommand("DELETE FROM Cart WHERE CustomerId = @CustomerId", conn, transaction);
                    delCartCmd.Parameters.AddWithValue("@CustomerId", customerId);
                    await delCartCmd.ExecuteNonQueryAsync();

                    using var delOrdersCmd = new SqlCommand("DELETE FROM Orders WHERE CustomerId = @CustomerId", conn, transaction);
                    delOrdersCmd.Parameters.AddWithValue("@CustomerId", customerId);
                    await delOrdersCmd.ExecuteNonQueryAsync();

                    using var delShippingCmd = new SqlCommand("DELETE FROM ShippingAddresses WHERE CustomerId = @CustomerId", conn, transaction);
                    delShippingCmd.Parameters.AddWithValue("@CustomerId", customerId);
                    await delShippingCmd.ExecuteNonQueryAsync();

                    using var delCustCmd = new SqlCommand("DELETE FROM Customers WHERE CustomerId = @CustomerId", conn, transaction);
                    delCustCmd.Parameters.AddWithValue("@CustomerId", customerId);
                    await delCustCmd.ExecuteNonQueryAsync();
                }
                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task DeleteInquiriesByEmailAsync(string email)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM ContactInquiries WHERE Email = @Email", conn);
            cmd.Parameters.AddWithValue("@Email", email);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
