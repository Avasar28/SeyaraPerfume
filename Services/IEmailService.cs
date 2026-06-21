using System.Threading.Tasks;

namespace SeyaraPerfume.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body, bool isHtml = true);
    Task SendWelcomeEmailAsync(string customerEmail, string customerName);
    Task SendOrderPlacedEmailAsync(string customerEmail, string customerName, string orderNumber, decimal totalAmount);
    Task SendPaymentSuccessEmailAsync(string customerEmail, string customerName, string orderNumber, string transactionId);
    Task SendPaymentFailedEmailAsync(string customerEmail, string customerName, string orderNumber);
    Task SendOrderShippedEmailAsync(string customerEmail, string customerName, string orderNumber, string carrier, string trackingNumber);
    Task SendOrderDeliveredEmailAsync(string customerEmail, string customerName, string orderNumber);
    Task SendPasswordResetEmailPlaceholderAsync(string customerEmail, string customerName, string resetLink);
    Task SendNewOrderAdminNotificationAsync(string orderNumber, decimal totalAmount);
    Task SendContactInquiryAdminNotificationAsync(string name, string email, string subject, string message);
    Task SendLowStockAdminNotificationPlaceholderAsync(string productName, string sizeName, int stockQuantity);
}
