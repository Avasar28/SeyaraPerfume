using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace SeyaraPerfume.Services;

public class EmailService : IEmailService
{
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public EmailService(IWebHostEnvironment env, IConfiguration config, ILogger<EmailService> _logger, IHttpContextAccessor httpContextAccessor)
    {
        _env = env;
        _config = config;
        this._logger = _logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true)
    {
        var fromEmail = _config["Smtp:FromEmail"] ?? "noreply@seyaraperfume.com";
        var fromName = _config["Smtp:FromName"] ?? "Seyara Perfume";
        var host = _config["Smtp:Host"];
        var username = _config["Smtp:Username"];
        
        // Log locally or print to stdout for debugging/simulating
        Console.WriteLine($"[EMAIL SENT] To: {to} | Subject: {subject}");

        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(username) || username.Contains("your-email@gmail.com"))
        {
            _logger.LogInformation($"SMTP not configured. Simulated dispatch to {to} for subject: {subject}");
            return;
        }

        try
        {
            var port = int.Parse(_config["Smtp:Port"] ?? "587");
            var password = _config["Smtp:Password"] ?? "";
            var enableSsl = bool.Parse(_config["Smtp:EnableSsl"] ?? "true");

            using var message = new MailMessage();
            message.From = new MailAddress(fromEmail, fromName);
            message.To.Add(new MailAddress(to));
            message.Subject = subject;
            message.Body = body;
            message.IsBodyHtml = isHtml;

            using var client = new SmtpClient(host, port);
            client.Credentials = new NetworkCredential(username, password);
            client.EnableSsl = enableSsl;

            await client.SendMailAsync(message);
            _logger.LogInformation($"Email sent successfully to {to}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send email to {to} for subject: {subject}");
            // Non-blocking: fail silently in case of network issues so the main application transaction proceeds
        }
    }

    private string GetBaseUrl()
    {
        var request = _httpContextAccessor.HttpContext?.Request;
        if (request != null)
        {
            return $"{request.Scheme}://{request.Host}";
        }
        return _config["Smtp:BaseUrl"] ?? "http://localhost:5067";
    }

    private async Task<string> LoadTemplateAsync(string templateName, Dictionary<string, string> replacements)
    {
        try
        {
            if (!replacements.ContainsKey("BaseUrl"))
            {
                replacements["BaseUrl"] = GetBaseUrl();
            }
            var templatePath = Path.Combine(_env.ContentRootPath, "Views", "EmailTemplates", $"{templateName}.html");
            if (!File.Exists(templatePath))
            {
                _logger.LogWarning($"Email template file not found: {templatePath}");
                // Create a basic fallback if file is missing
                var fallback = "<h2>Seyara Perfume</h2>";
                foreach (var pair in replacements)
                {
                    fallback += $"<p><strong>{pair.Key}:</strong> {pair.Value}</p>";
                }
                return fallback;
            }

            var html = await File.ReadAllTextAsync(templatePath);
            foreach (var pair in replacements)
            {
                html = html.Replace($"{{{pair.Key}}}", pair.Value);
            }
            return html;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error loading email template: {templateName}");
            return string.Empty;
        }
    }

    public async Task SendWelcomeEmailAsync(string customerEmail, string customerName)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName }
        };
        var body = await LoadTemplateAsync("Welcome", replacements);
        await SendEmailAsync(customerEmail, "Welcome to Seyara Perfume", body);
    }

    public async Task SendOrderPlacedEmailAsync(string customerEmail, string customerName, string orderNumber, decimal totalAmount)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName },
            { "OrderNumber", orderNumber },
            { "TotalAmount", totalAmount.ToString("N2") }
        };
        var body = await LoadTemplateAsync("OrderPlaced", replacements);
        await SendEmailAsync(customerEmail, $"Your Seyara Order {orderNumber} has been received", body);
    }

    public async Task SendPaymentSuccessEmailAsync(string customerEmail, string customerName, string orderNumber, string transactionId)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName },
            { "OrderNumber", orderNumber },
            { "TransactionId", transactionId }
        };
        var body = await LoadTemplateAsync("PaymentSuccess", replacements);
        await SendEmailAsync(customerEmail, $"Payment Confirmed for Seyara Order {orderNumber}", body);
    }

    public async Task SendPaymentFailedEmailAsync(string customerEmail, string customerName, string orderNumber)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName },
            { "OrderNumber", orderNumber }
        };
        var body = await LoadTemplateAsync("PaymentFailed", replacements);
        await SendEmailAsync(customerEmail, $"Payment Failed for Seyara Order {orderNumber}", body);
    }

    public async Task SendOrderShippedEmailAsync(string customerEmail, string customerName, string orderNumber, string carrier, string trackingNumber)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName },
            { "OrderNumber", orderNumber },
            { "Carrier", carrier ?? "Standard Courier" },
            { "TrackingNumber", trackingNumber ?? "N/A" }
        };
        var body = await LoadTemplateAsync("OrderShipped", replacements);
        await SendEmailAsync(customerEmail, $"Your Seyara Scent {orderNumber} is En Route", body);
    }

    public async Task SendOrderDeliveredEmailAsync(string customerEmail, string customerName, string orderNumber)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName },
            { "OrderNumber", orderNumber }
        };
        var body = await LoadTemplateAsync("OrderDelivered", replacements);
        await SendEmailAsync(customerEmail, $"Your Seyara Scent {orderNumber} has been Delivered", body);
    }

    public async Task SendPasswordResetEmailPlaceholderAsync(string customerEmail, string customerName, string resetLink)
    {
        var replacements = new Dictionary<string, string>
        {
            { "CustomerName", customerName },
            { "ResetLink", resetLink }
        };
        var body = await LoadTemplateAsync("PasswordReset", replacements);
        await SendEmailAsync(customerEmail, "Reset Your Seyara Password", body);
    }

    public async Task SendNewOrderAdminNotificationAsync(string orderNumber, decimal totalAmount)
    {
        var adminEmail = _config["Smtp:AdminEmail"] ?? "admin@seyaraperfume.com";
        var replacements = new Dictionary<string, string>
        {
            { "OrderNumber", orderNumber },
            { "TotalAmount", totalAmount.ToString("N2") }
        };
        var body = await LoadTemplateAsync("NewOrderAdmin", replacements);
        await SendEmailAsync(adminEmail, $"Admin Notification: New Order placed {orderNumber}", body);
    }

    public async Task SendContactInquiryAdminNotificationAsync(string name, string email, string subject, string message)
    {
        var adminEmail = _config["Smtp:AdminEmail"] ?? "admin@seyaraperfume.com";
        var replacements = new Dictionary<string, string>
        {
            { "Name", name },
            { "Email", email },
            { "Subject", subject },
            { "Message", message }
        };
        var body = await LoadTemplateAsync("ContactInquiryAdmin", replacements);
        await SendEmailAsync(adminEmail, $"Admin Notification: Contact Inquiry - {subject}", body);
    }

    public async Task SendLowStockAdminNotificationPlaceholderAsync(string productName, string sizeName, int stockQuantity)
    {
        var adminEmail = _config["Smtp:AdminEmail"] ?? "admin@seyaraperfume.com";
        var replacements = new Dictionary<string, string>
        {
            { "ProductName", productName },
            { "SizeName", sizeName },
            { "StockQuantity", stockQuantity.ToString() }
        };
        var body = await LoadTemplateAsync("LowStockAdmin", replacements);
        await SendEmailAsync(adminEmail, $"Admin Alert: Low Stock for {productName} ({sizeName})", body);
    }
}
