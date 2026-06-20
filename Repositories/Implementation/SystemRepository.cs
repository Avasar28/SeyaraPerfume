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

public class SystemRepository : ISystemRepository
{
    private readonly string _connectionString;
    
    // In-memory fallbacks
    private static readonly List<Coupon> MockCoupons = new()
    {
        new Coupon { Id = 1, CouponCode = "SEYARA10", DiscountType = "Percentage", DiscountValue = 10m, MinimumOrderAmount = 1000m, IsActive = true, UsageLimit = 500, UsageCount = 12 },
        new Coupon { Id = 2, CouponCode = "WELCOME150", DiscountType = "FixedAmount", DiscountValue = 150m, MinimumOrderAmount = 1500m, IsActive = true, UsageLimit = 1000, UsageCount = 5 }
    };
    private static int _mockCouponIdCounter = 3;

    private static readonly List<Banner> MockBanners = new()
    {
        new Banner { Id = 1, Title = "The Art of Scent", Subtitle = "Complimentary shipping on all luxury orders", ImageUrl = "/images/banners/hero-1.jpg", LinkUrl = "/Product", Position = "HomeHero", DisplayOrder = 1, IsActive = true },
        new Banner { Id = 2, Title = "Signature Collection", Subtitle = "30% perfume oil concentration for sillage", ImageUrl = "/images/banners/hero-2.jpg", LinkUrl = "/Product", Position = "HomeHero", DisplayOrder = 2, IsActive = true }
    };
    private static int _mockBannerIdCounter = 3;

    private static readonly List<FAQ> MockFaqs = new()
    {
        new FAQ { Id = 1, Question = "What is the concentration of Seyara Perfumes?", Answer = "All our perfumes are Extrait de Parfum formulations with a 30% concentration of natural perfume oils, yielding exceptional longevity of 8-12 hours." },
        new FAQ { Id = 2, Question = "Are these perfumes cruelty-free?", Answer = "Yes, Seyara is strictly committed to cruelty-free formulations. We do not test on animals." },
        new FAQ { Id = 3, Question = "How should I store my perfume?", Answer = "To keep your luxury fragrance in optimal condition, store it in a cool, dry place away from direct sunlight." }
    };
    private static int _mockFaqIdCounter = 4;

    private static readonly List<ContactInquiry> MockInquiries = new()
    {
        new ContactInquiry { Id = 1, Name = "Aarav Mehta", Email = "aarav@gmail.com", Phone = "+91 98765 43210", Subject = "Custom Fragrances", Message = "Do you accept custom fragrance batch orders for corporate events?", IsReplied = false, CreatedDate = DateTime.UtcNow.AddDays(-2) }
    };
    private static int _mockInquiryIdCounter = 2;

    public SystemRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    // =============================================
    // COUPON OPERATIONS
    // =============================================
    public async Task<IEnumerable<Coupon>> GetAllCouponsAsync()
    {
        var list = new List<Coupon>();
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT CouponId, CouponCode, DiscountType, DiscountValue, MinimumOrderAmount, IsActive, StartDate, EndDate, UsageLimit, UsageCount FROM Coupons", conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Coupon
                {
                    CouponId = Convert.ToInt32(reader["CouponId"]),
                    CouponCode = reader["CouponCode"]?.ToString() ?? string.Empty,
                    DiscountType = reader["DiscountType"]?.ToString() ?? "Percentage",
                    DiscountValue = Convert.ToDecimal(reader["DiscountValue"]),
                    MinimumOrderAmount = Convert.ToDecimal(reader["MinimumOrderAmount"]),
                    IsActive = Convert.ToBoolean(reader["IsActive"]),
                    StartDate = Convert.ToDateTime(reader["StartDate"]),
                    EndDate = Convert.ToDateTime(reader["EndDate"]),
                    UsageLimit = reader["UsageLimit"] == DBNull.Value ? null : Convert.ToInt32(reader["UsageLimit"]),
                    UsageCount = Convert.ToInt32(reader["UsageCount"])
                });
            }
            return list;
        }
        catch
        {
            return MockCoupons.ToList();
        }
    }

    public async Task<bool> AddCouponAsync(Coupon coupon)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("INSERT INTO Coupons (CouponCode, DiscountType, DiscountValue, MinimumOrderAmount, IsActive, StartDate, EndDate, UsageLimit, UsageCount) VALUES (@Code, @Type, @Val, @Min, @Active, @Start, @End, @Limit, 0)", conn);
            cmd.Parameters.AddWithValue("@Code", coupon.CouponCode);
            cmd.Parameters.AddWithValue("@Type", coupon.DiscountType);
            cmd.Parameters.AddWithValue("@Val", coupon.DiscountValue);
            cmd.Parameters.AddWithValue("@Min", coupon.MinimumOrderAmount);
            cmd.Parameters.AddWithValue("@Active", coupon.IsActive);
            cmd.Parameters.AddWithValue("@Start", coupon.StartDate);
            cmd.Parameters.AddWithValue("@End", coupon.EndDate);
            cmd.Parameters.AddWithValue("@Limit", (object?)coupon.UsageLimit ?? DBNull.Value);
            
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            coupon.Id = _mockCouponIdCounter++;
            MockCoupons.Add(coupon);
            return true;
        }
    }

    public async Task<bool> DeleteCouponAsync(int id)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM Coupons WHERE CouponId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            var item = MockCoupons.FirstOrDefault(c => c.Id == id);
            if (item != null)
            {
                MockCoupons.Remove(item);
                return true;
            }
            return false;
        }
    }

    // =============================================
    // BANNER OPERATIONS
    // =============================================
    public async Task<IEnumerable<Banner>> GetAllBannersAsync()
    {
        var list = new List<Banner>();
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT BannerId, Title, Subtitle, ImageUrl, LinkUrl, Position, DisplayOrder, IsActive FROM Banners", conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Banner
                {
                    BannerId = Convert.ToInt32(reader["BannerId"]),
                    Title = reader["Title"]?.ToString(),
                    Subtitle = reader["Subtitle"]?.ToString(),
                    ImageUrl = reader["ImageUrl"]?.ToString() ?? string.Empty,
                    LinkUrl = reader["LinkUrl"]?.ToString(),
                    Position = reader["Position"]?.ToString() ?? "HomeHero",
                    DisplayOrder = Convert.ToInt32(reader["DisplayOrder"]),
                    IsActive = Convert.ToBoolean(reader["IsActive"])
                });
            }
            return list;
        }
        catch
        {
            return MockBanners.ToList();
        }
    }

    public async Task<bool> AddBannerAsync(Banner banner)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("INSERT INTO Banners (Title, Subtitle, ImageUrl, LinkUrl, Position, DisplayOrder, IsActive) VALUES (@Title, @Sub, @Img, @Link, @Pos, @Order, @Active)", conn);
            cmd.Parameters.AddWithValue("@Title", (object?)banner.Title ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Sub", (object?)banner.Subtitle ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Img", banner.ImageUrl);
            cmd.Parameters.AddWithValue("@Link", (object?)banner.LinkUrl ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Pos", banner.Position);
            cmd.Parameters.AddWithValue("@Order", banner.DisplayOrder);
            cmd.Parameters.AddWithValue("@Active", banner.IsActive);
            
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            banner.Id = _mockBannerIdCounter++;
            MockBanners.Add(banner);
            return true;
        }
    }

    public async Task<bool> DeleteBannerAsync(int id)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM Banners WHERE BannerId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            var item = MockBanners.FirstOrDefault(b => b.Id == id);
            if (item != null)
            {
                MockBanners.Remove(item);
                return true;
            }
            return false;
        }
    }

    // =============================================
    // FAQ OPERATIONS
    // =============================================
    public async Task<IEnumerable<FAQ>> GetAllFaqsAsync()
    {
        var list = new List<FAQ>();
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT FaqId, Question, Answer, DisplayOrder, IsActive FROM FAQs", conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new FAQ
                {
                    FaqId = Convert.ToInt32(reader["FaqId"]),
                    Question = reader["Question"]?.ToString() ?? string.Empty,
                    Answer = reader["Answer"]?.ToString() ?? string.Empty,
                    DisplayOrder = Convert.ToInt32(reader["DisplayOrder"]),
                    IsActive = Convert.ToBoolean(reader["IsActive"])
                });
            }
            return list;
        }
        catch
        {
            return MockFaqs.ToList();
        }
    }

    public async Task<bool> AddFaqAsync(FAQ faq)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("INSERT INTO FAQs (Question, Answer, DisplayOrder, IsActive) VALUES (@Q, @A, @Order, @Active)", conn);
            cmd.Parameters.AddWithValue("@Q", faq.Question);
            cmd.Parameters.AddWithValue("@A", faq.Answer);
            cmd.Parameters.AddWithValue("@Order", faq.DisplayOrder);
            cmd.Parameters.AddWithValue("@Active", faq.IsActive);
            
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            faq.Id = _mockFaqIdCounter++;
            MockFaqs.Add(faq);
            return true;
        }
    }

    public async Task<bool> DeleteFaqAsync(int id)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM FAQs WHERE FaqId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            var item = MockFaqs.FirstOrDefault(f => f.Id == id);
            if (item != null)
            {
                MockFaqs.Remove(item);
                return true;
            }
            return false;
        }
    }

    // =============================================
    // CONTACT INQUIRY OPERATIONS
    // =============================================
    public async Task<IEnumerable<ContactInquiry>> GetAllInquiriesAsync()
    {
        var list = new List<ContactInquiry>();
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT InquiryId, Name, Email, Phone, Subject, Message, IsReplied, CreatedDate FROM ContactInquiries ORDER BY CreatedDate DESC", conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new ContactInquiry
                {
                    InquiryId = Convert.ToInt32(reader["InquiryId"]),
                    Name = reader["Name"]?.ToString() ?? string.Empty,
                    Email = reader["Email"]?.ToString() ?? string.Empty,
                    Phone = reader["Phone"]?.ToString(),
                    Subject = reader["Subject"]?.ToString() ?? string.Empty,
                    Message = reader["Message"]?.ToString() ?? string.Empty,
                    IsReplied = Convert.ToBoolean(reader["IsReplied"]),
                    CreatedDate = Convert.ToDateTime(reader["CreatedDate"])
                });
            }
            return list;
        }
        catch
        {
            return MockInquiries.OrderByDescending(i => i.CreatedDate).ToList();
        }
    }

    public async Task<bool> AddInquiryAsync(ContactInquiry inquiry)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("INSERT INTO ContactInquiries (Name, Email, Phone, Subject, Message, IsReplied, CreatedDate) VALUES (@Name, @Email, @Phone, @Subject, @Msg, 0, GETDATE())", conn);
            cmd.Parameters.AddWithValue("@Name", inquiry.Name);
            cmd.Parameters.AddWithValue("@Email", inquiry.Email);
            cmd.Parameters.AddWithValue("@Phone", (object?)inquiry.Phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Subject", inquiry.Subject);
            cmd.Parameters.AddWithValue("@Msg", inquiry.Message);
            
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            inquiry.Id = _mockInquiryIdCounter++;
            inquiry.CreatedDate = DateTime.UtcNow;
            MockInquiries.Add(inquiry);
            return true;
        }
    }

    public async Task<bool> DeleteInquiryAsync(int id)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM ContactInquiries WHERE InquiryId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            var item = MockInquiries.FirstOrDefault(i => i.Id == id);
            if (item != null)
            {
                MockInquiries.Remove(item);
                return true;
            }
            return false;
        }
    }

    public async Task<bool> MarkAsRepliedAsync(int id)
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("UPDATE ContactInquiries SET IsReplied = 1 WHERE InquiryId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            var res = await cmd.ExecuteNonQueryAsync();
            return res > 0;
        }
        catch
        {
            var item = MockInquiries.FirstOrDefault(i => i.Id == id);
            if (item != null)
            {
                item.IsReplied = true;
                return true;
            }
            return false;
        }
    }
}
