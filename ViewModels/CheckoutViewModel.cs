using SeyaraPerfume.Models;
using System.ComponentModel.DataAnnotations;

namespace SeyaraPerfume.ViewModels;

public class CheckoutViewModel
{
    public IEnumerable<CartItem> CartItems { get; set; } = new List<CartItem>();
    
    public decimal SubTotal { get; set; }
    public decimal CouponDiscount { get; set; }
    public decimal ShippingCharge { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TaxAmount { get; set; }

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [Phone(ErrorMessage = "Invalid phone number")]
    public string Phone { get; set; } = string.Empty;

    public AddressViewModel ShippingAddress { get; set; } = new();

    public AddressViewModel BillingAddress { get; set; } = new();

    public bool SameAsShipping { get; set; } = true;

    [Required(ErrorMessage = "Please select a payment method")]
    public string PaymentMethod { get; set; } = "COD"; // "COD" or "Razorpay"

    public string? CouponCode { get; set; }
}
