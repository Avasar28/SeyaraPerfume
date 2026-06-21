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

public class OrderRepository : IOrderRepository
{
    private readonly string _connectionString;
    private static readonly List<Order> MockOrders = new();
    private static int _mockOrderIdCounter = 1;

    public OrderRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        EnsureDatabaseSchema();
    }

    private void EnsureDatabaseSchema()
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();
            var checkCmd = new SqlCommand(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'TransactionId')
                BEGIN
                    ALTER TABLE Orders ADD 
                        TransactionId NVARCHAR(150) NULL,
                        RazorpayOrderId NVARCHAR(100) NULL,
                        RazorpayPaymentId NVARCHAR(100) NULL,
                        RazorpaySignature NVARCHAR(255) NULL,
                        PaymentDate DATETIME NULL;
                END
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'TaxAmount')
                BEGIN
                    ALTER TABLE Orders ADD TaxAmount DECIMAL(18,2) NOT NULL DEFAULT 0;
                END
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'UpdatedDate')
                BEGIN
                    ALTER TABLE Orders ADD UpdatedDate DATETIME NULL;
                END", connection);
            checkCmd.ExecuteNonQuery();

            // Re-create sp_CreateOrder dynamically to sync database parameters (e.g. TaxAmount, PaymentMethod/Status additions)
            var updateSpCmd = new SqlCommand(@"
                CREATE OR ALTER PROCEDURE sp_CreateOrder
                    @UserId INT,
                    @SubTotal DECIMAL(18,2),
                    @CouponDiscount DECIMAL(18,2),
                    @ShippingCharge DECIMAL(18,2),
                    @TaxAmount DECIMAL(18,2),
                    @TotalAmount DECIMAL(18,2),
                    @ShippingAddress NVARCHAR(255),
                    @City NVARCHAR(100),
                    @PostalCode NVARCHAR(20),
                    @Country NVARCHAR(100),
                    @PaymentMethod NVARCHAR(100),
                    @Status NVARCHAR(50),
                    @PaymentStatus NVARCHAR(50)
                AS
                BEGIN
                    DECLARE @Today NVARCHAR(8) = CONVERT(NVARCHAR(8), GETDATE(), 112);
                    DECLARE @Prefix NVARCHAR(50) = 'SEYARA-' + @Today + '-';
                    DECLARE @NextNo INT;
                    DECLARE @OrderNumber NVARCHAR(100);

                    SELECT @NextNo = ISNULL(MAX(CAST(RIGHT(OrderNumber, 4) AS INT)), 0) + 1
                    FROM Orders WITH (UPDLOCK, HOLDLOCK)
                    WHERE OrderNumber LIKE @Prefix + '%';

                    SET @OrderNumber = @Prefix + RIGHT('0000' + CAST(@NextNo AS NVARCHAR(10)), 4);

                    INSERT INTO Orders (CustomerId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, ShippingAddress, City, PostalCode, Country, PaymentMethod)
                    VALUES (@UserId, @OrderNumber, GETDATE(), @SubTotal, @CouponDiscount, @ShippingCharge, @TaxAmount, @TotalAmount, @Status, @PaymentStatus, @ShippingAddress, @City, @PostalCode, @Country, @PaymentMethod);
                    
                    DECLARE @OrderId INT = SCOPE_IDENTITY();

                    SELECT @OrderId AS NewId, @OrderNumber AS OrderNumber;
                END", connection);
            updateSpCmd.ExecuteNonQuery();

            // Re-create sp_UpdateOrderStatus to ensure stock restoration on cancel is in place
            var updateStatusSpCmd = new SqlCommand(@"
                CREATE OR ALTER PROCEDURE sp_UpdateOrderStatus
                    @OrderId INT,
                    @Status NVARCHAR(50)
                AS
                BEGIN
                    DECLARE @CurrentStatus NVARCHAR(50);
                    SELECT @CurrentStatus = Status FROM Orders WHERE OrderId = @OrderId;

                    IF @CurrentStatus IS NULL
                    BEGIN
                        RAISERROR('Order not found.', 16, 1); RETURN;
                    END

                    IF @CurrentStatus = 'Cancelled' AND @Status <> 'Cancelled'
                    BEGIN
                        RAISERROR('Cancelled orders cannot be reopened.', 16, 1); RETURN;
                    END

                    BEGIN TRANSACTION;
                    BEGIN TRY
                        IF @Status = 'Cancelled' AND @CurrentStatus <> 'Cancelled'
                        BEGIN
                            UPDATE ps
                            SET ps.StockQuantity = ps.StockQuantity + item_totals.TotalQuantity
                            FROM ProductSizes ps
                            INNER JOIN (
                                SELECT ProductSizeId, SUM(Quantity) AS TotalQuantity
                                FROM OrderItems WHERE OrderId = @OrderId
                                GROUP BY ProductSizeId
                            ) item_totals ON ps.ProductSizeId = item_totals.ProductSizeId;
                        END

                        UPDATE Orders SET Status = @Status WHERE OrderId = @OrderId;
                        COMMIT TRANSACTION;
                    END TRY
                    BEGIN CATCH
                        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
                        DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
                        DECLARE @ErrorState INT = ERROR_STATE();
                        RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
                    END CATCH
                END", connection);
            updateStatusSpCmd.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error ensuring database schema in OrderRepository: {ex.Message}");
        }
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetOrderById", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Id", id);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var order = MapOrder(reader);
                reader.Close(); // Close the first reader to execute the details command
                
                // Load detailed order items
                using var detailsCmd = new SqlCommand("sp_GetOrderDetailsByOrderId", connection);
                detailsCmd.CommandType = CommandType.StoredProcedure;
                detailsCmd.Parameters.AddWithValue("@OrderId", id);
                
                using var detailsReader = await detailsCmd.ExecuteReaderAsync();
                while (await detailsReader.ReadAsync())
                {
                    order.OrderDetails.Add(new OrderDetail
                    {
                        Id = Convert.ToInt32(detailsReader["Id"]),
                        OrderId = Convert.ToInt32(detailsReader["OrderId"]),
                        ProductId = Convert.ToInt32(detailsReader["ProductId"]),
                        Quantity = Convert.ToInt32(detailsReader["Quantity"]),
                        UnitPrice = Convert.ToDecimal(detailsReader["UnitPrice"]),
                        SelectedVolume = detailsReader["SelectedVolume"]?.ToString() ?? string.Empty,
                        Product = new Product
                        {
                            Id = Convert.ToInt32(detailsReader["ProductId"]),
                            Name = detailsReader["Name"]?.ToString() ?? string.Empty,
                            ImageUrl = detailsReader["ImageUrl"]?.ToString() ?? string.Empty,
                            Volume = detailsReader["SelectedVolume"]?.ToString() ?? string.Empty
                        }
                    });
                }
                
                return order;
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
            return MockOrders.FirstOrDefault(o => o.Id == id);
        }
    }

    public async Task<IEnumerable<Order>> GetByUserIdAsync(int userId)
    {
        var orders = new List<Order>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetOrdersByUserId", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@UserId", userId);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(MapOrder(reader));
            }
            return orders;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetByUserIdAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetByUserIdAsync, falling back to mock: {ex.Message}");
            return MockOrders.Where(o => o.UserId == userId).ToList();
        }
    }

    public async Task<IEnumerable<Order>> GetAllOrdersAsync()
    {
        var orders = new List<Order>();
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_GetAllOrders", connection);
            command.CommandType = CommandType.StoredProcedure;

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(MapOrder(reader));
            }
            return orders;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in GetAllOrdersAsync: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DB connection failed in GetAllOrdersAsync, falling back to mock: {ex.Message}");
            return MockOrders.ToList();
        }
    }

    public async Task<bool> CreateOrderAsync(Order order)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                using var command = new SqlCommand("sp_CreateOrder", connection, transaction);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@UserId", order.UserId);
                command.Parameters.AddWithValue("@SubTotal", order.SubTotal);
                command.Parameters.AddWithValue("@CouponDiscount", order.CouponDiscount);
                command.Parameters.AddWithValue("@ShippingCharge", order.ShippingCharge);
                command.Parameters.AddWithValue("@TaxAmount", order.TaxAmount);
                command.Parameters.AddWithValue("@TotalAmount", order.TotalAmount);
                command.Parameters.AddWithValue("@ShippingAddress", order.ShippingAddress);
                command.Parameters.AddWithValue("@City", order.City);
                command.Parameters.AddWithValue("@PostalCode", order.PostalCode);
                command.Parameters.AddWithValue("@Country", order.Country);
                command.Parameters.AddWithValue("@PaymentMethod", order.PaymentMethod);
                command.Parameters.AddWithValue("@Status", order.Status);
                command.Parameters.AddWithValue("@PaymentStatus", order.PaymentStatus);

                int orderId = 0;
                string orderNumber = string.Empty;

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        orderId = Convert.ToInt32(reader["NewId"]);
                        orderNumber = reader["OrderNumber"]?.ToString() ?? string.Empty;
                    }
                }

                if (orderId == 0)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                order.Id = orderId;
                order.OrderNumber = orderNumber;

                foreach (var detail in order.OrderDetails)
                {
                    using var detailCmd = new SqlCommand("sp_CreateOrderDetail", connection, transaction);
                    detailCmd.CommandType = CommandType.StoredProcedure;
                    detailCmd.Parameters.AddWithValue("@OrderId", orderId);
                    detailCmd.Parameters.AddWithValue("@ProductId", detail.ProductId);
                    detailCmd.Parameters.AddWithValue("@Quantity", detail.Quantity);
                    detailCmd.Parameters.AddWithValue("@UnitPrice", detail.UnitPrice);
                    detailCmd.Parameters.AddWithValue("@SelectedVolume", detail.SelectedVolume);

                    await detailCmd.ExecuteNonQueryAsync();
                }

                // Clear cart via stored procedure sp_ClearCart
                using var clearCartCmd = new SqlCommand("sp_ClearCart", connection, transaction);
                clearCartCmd.CommandType = CommandType.StoredProcedure;
                clearCartCmd.Parameters.AddWithValue("@UserId", order.UserId);
                await clearCartCmd.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
                return true;
            }
            catch (SqlException ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"SQL Exception in CreateOrderAsync: {ex.Message}");
                throw;
            }
        }
        catch (Exception ex) when (ex is not SqlException)
        {
            order.Id = _mockOrderIdCounter++;
            order.OrderDate = DateTime.UtcNow;
            if (string.IsNullOrEmpty(order.OrderNumber))
            {
                string dateStr = DateTime.UtcNow.ToString("yyyyMMdd");
                order.OrderNumber = $"SEYARA-{dateStr}-{_mockOrderIdCounter:D4}";
            }
            foreach (var det in order.OrderDetails)
            {
                det.OrderId = order.Id;
                det.Product = GetMockProduct(det.ProductId, det.SelectedVolume);
            }
            MockOrders.Add(order);
            return true;
        }
    }

    public async Task<bool> UpdateOrderStatusAsync(int orderId, string status)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_UpdateOrderStatus", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@OrderId", orderId);
            command.Parameters.AddWithValue("@Status", status);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in UpdateOrderStatusAsync: {ex.Message}");
            throw;
        }
        catch (Exception)
        {
            var existing = MockOrders.FirstOrDefault(o => o.Id == orderId);
            if (existing != null)
            {
                existing.Status = status;
                return true;
            }
            return false;
        }
    }

    public async Task<bool> UpdatePaymentStatusAsync(int orderId, string paymentStatus)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_UpdatePaymentStatus", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@OrderId", orderId);
            command.Parameters.AddWithValue("@PaymentStatus", paymentStatus);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in UpdatePaymentStatusAsync: {ex.Message}");
            throw;
        }
        catch (Exception)
        {
            var existing = MockOrders.FirstOrDefault(o => o.Id == orderId);
            if (existing != null)
            {
                existing.PaymentStatus = paymentStatus;
                return true;
            }
            return false;
        }
    }

    public async Task<bool> UpdatePaymentDetailsAsync(int orderId, string? transactionId, string? razorpayOrderId, string? razorpayPaymentId, string? razorpaySignature, string paymentStatus, string status)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(@"
                UPDATE Orders 
                SET TransactionId = @TransactionId,
                    RazorpayOrderId = @RazorpayOrderId,
                    RazorpayPaymentId = @RazorpayPaymentId,
                    RazorpaySignature = @RazorpaySignature,
                    PaymentStatus = @PaymentStatus,
                    Status = @Status,
                    PaymentDate = @PaymentDate,
                    UpdatedDate = GETDATE()
                WHERE OrderId = @OrderId", connection);
            
            command.Parameters.AddWithValue("@OrderId", orderId);
            command.Parameters.AddWithValue("@TransactionId", (object?)transactionId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RazorpayOrderId", (object?)razorpayOrderId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RazorpayPaymentId", (object?)razorpayPaymentId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RazorpaySignature", (object?)razorpaySignature ?? DBNull.Value);
            command.Parameters.AddWithValue("@PaymentStatus", paymentStatus);
            command.Parameters.AddWithValue("@Status", status);
            command.Parameters.AddWithValue("@PaymentDate", paymentStatus == "Paid" ? (object)DateTime.UtcNow : DBNull.Value);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in UpdatePaymentDetailsAsync: {ex.Message}");
            throw;
        }
        catch (Exception)
        {
            var existing = MockOrders.FirstOrDefault(o => o.Id == orderId);
            if (existing != null)
            {
                existing.TransactionId = transactionId;
                existing.RazorpayOrderId = razorpayOrderId;
                existing.RazorpayPaymentId = razorpayPaymentId;
                existing.RazorpaySignature = razorpaySignature;
                existing.PaymentStatus = paymentStatus;
                existing.Status = status;
                existing.PaymentDate = paymentStatus == "Paid" ? DateTime.UtcNow : null;
                return true;
            }
            return false;
        }
    }

    public async Task<bool> UpdateTrackingAsync(int orderId, string? shippingMethod, string? trackingNumber)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(@"
                UPDATE Orders 
                SET ShippingMethod = @ShippingMethod,
                    TrackingNumber = @TrackingNumber,
                    UpdatedDate = GETDATE()
                WHERE OrderId = @OrderId", connection);
            command.Parameters.AddWithValue("@OrderId", orderId);
            command.Parameters.AddWithValue("@ShippingMethod", (object?)shippingMethod ?? DBNull.Value);
            command.Parameters.AddWithValue("@TrackingNumber", (object?)trackingNumber ?? DBNull.Value);

            await connection.OpenAsync();
            var result = await command.ExecuteNonQueryAsync();
            return result > 0;
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL Exception in UpdateTrackingAsync: {ex.Message}");
            throw;
        }
        catch (Exception)
        {
            var existing = MockOrders.FirstOrDefault(o => o.Id == orderId);
            if (existing != null)
            {
                existing.ShippingMethod = shippingMethod;
                existing.TrackingNumber = trackingNumber;
                return true;
            }
            return false;
        }
    }

    private static Order MapOrder(SqlDataReader reader)
    {
        var order = new Order
        {
            Id = Convert.ToInt32(reader["Id"]),
            UserId = Convert.ToInt32(reader["UserId"]),
            OrderNumber = reader["OrderNumber"]?.ToString() ?? string.Empty,
            OrderDate = Convert.ToDateTime(reader["OrderDate"]),
            TotalAmount = Convert.ToDecimal(reader["TotalAmount"]),
            Status = reader["Status"]?.ToString() ?? "Pending",
            ShippingAddress = reader["ShippingAddress"]?.ToString() ?? string.Empty,
            City = reader["City"]?.ToString() ?? string.Empty,
            PostalCode = reader["PostalCode"]?.ToString() ?? string.Empty,
            Country = reader["Country"]?.ToString() ?? string.Empty
        };

        // Try reading optional columns safely
        try { order.SubTotal = Convert.ToDecimal(reader["SubTotal"]); } catch { order.SubTotal = order.TotalAmount; }
        try { order.CouponDiscount = Convert.ToDecimal(reader["CouponDiscount"]); } catch { order.CouponDiscount = 0; }
        try { order.ShippingCharge = Convert.ToDecimal(reader["ShippingCharge"]); } catch { order.ShippingCharge = 0; }
        try { order.PaymentStatus = reader["PaymentStatus"]?.ToString() ?? "Pending"; } catch { order.PaymentStatus = "Pending"; }
        try { order.PaymentMethod = reader["PaymentMethod"]?.ToString() ?? "COD"; } catch { order.PaymentMethod = "COD"; }
        try { order.ShippingMethod = reader["ShippingMethod"] == DBNull.Value ? null : reader["ShippingMethod"]?.ToString(); } catch { }
        try { order.TrackingNumber = reader["TrackingNumber"] == DBNull.Value ? null : reader["TrackingNumber"]?.ToString(); } catch { }
        try { order.TransactionId = reader["TransactionId"] == DBNull.Value ? null : reader["TransactionId"]?.ToString(); } catch { }
        try { order.RazorpayOrderId = reader["RazorpayOrderId"] == DBNull.Value ? null : reader["RazorpayOrderId"]?.ToString(); } catch { }
        try { order.RazorpayPaymentId = reader["RazorpayPaymentId"] == DBNull.Value ? null : reader["RazorpayPaymentId"]?.ToString(); } catch { }
        try { order.RazorpaySignature = reader["RazorpaySignature"] == DBNull.Value ? null : reader["RazorpaySignature"]?.ToString(); } catch { }
        try { order.PaymentDate = reader["PaymentDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["PaymentDate"]); } catch { }
        try { order.TaxAmount = Convert.ToDecimal(reader["TaxAmount"]); } catch { order.TaxAmount = 0; }

        return order;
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
