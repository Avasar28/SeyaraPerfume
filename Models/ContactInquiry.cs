using System;

namespace SeyaraPerfume.Models;

public class ContactInquiry
{
    public int InquiryId { get; set; }
    public int Id 
    { 
        get => InquiryId; 
        set => InquiryId = value; 
    }

    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsReplied { get; set; } = false;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
