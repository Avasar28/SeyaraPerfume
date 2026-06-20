using SeyaraPerfume.Models;

namespace SeyaraPerfume.Repositories.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);
    Task<IEnumerable<Order>> GetByUserIdAsync(int userId);
    Task<IEnumerable<Order>> GetAllOrdersAsync();
    Task<bool> CreateOrderAsync(Order order);
    Task<bool> UpdateOrderStatusAsync(int orderId, string status);
    Task<bool> UpdatePaymentStatusAsync(int orderId, string paymentStatus);
}
