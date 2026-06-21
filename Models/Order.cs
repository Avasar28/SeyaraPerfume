namespace SeyaraPerfume.Models;

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal SubTotal { get; set; }
    public decimal CouponDiscount { get; set; }
    public decimal ShippingCharge { get; set; }
    public decimal TaxAmount { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Confirmed, Packed, Shipped, Delivered, Cancelled
    public string PaymentStatus { get; set; } = "Pending"; // Pending, Paid, Failed
    public string PaymentMethod { get; set; } = "COD"; // COD, Razorpay
    public string ShippingAddress { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? ShippingMethod { get; set; }
    public string? TrackingNumber { get; set; }
    
    // Razorpay and Payment tracking properties
    public string? TransactionId { get; set; }
    public string? RazorpayOrderId { get; set; }
    public string? RazorpayPaymentId { get; set; }
    public string? RazorpaySignature { get; set; }
    public DateTime? PaymentDate { get; set; }

    public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    public User? User { get; set; }
}
