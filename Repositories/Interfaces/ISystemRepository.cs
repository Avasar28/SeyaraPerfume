using SeyaraPerfume.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SeyaraPerfume.Repositories.Interfaces;

public interface ISystemRepository
{
    // Coupon contracts
    Task<IEnumerable<Coupon>> GetAllCouponsAsync();
    Task<bool> AddCouponAsync(Coupon coupon);
    Task<bool> DeleteCouponAsync(int id);

    // Banner contracts
    Task<IEnumerable<Banner>> GetAllBannersAsync();
    Task<bool> AddBannerAsync(Banner banner);
    Task<bool> DeleteBannerAsync(int id);

    // FAQ contracts
    Task<IEnumerable<FAQ>> GetAllFaqsAsync();
    Task<bool> AddFaqAsync(FAQ faq);
    Task<bool> DeleteFaqAsync(int id);

    // Inquiry contracts
    Task<IEnumerable<ContactInquiry>> GetAllInquiriesAsync();
    Task<bool> AddInquiryAsync(ContactInquiry inquiry);
    Task<bool> DeleteInquiryAsync(int id);
    Task<bool> MarkAsRepliedAsync(int id);
}
