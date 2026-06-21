using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    /// <summary>
    /// Page Object Model for the public Contact Us page (/Home/Contact).
    /// Covers form field filling and submission.
    /// </summary>
    public class ContactUsPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public ContactUsPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        /// <summary>Navigate directly to the Contact page.</summary>
        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Home/Contact");
            await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }

        // ── Form field helpers ─────────────────────────────────────────────────

        public async Task FillNameAsync(string name)
            => await _page.Locator("input[id='Name']").FillAsync(name);

        public async Task FillEmailAsync(string email)
            => await _page.Locator("input[id='Email']").FillAsync(email);

        public async Task FillPhoneAsync(string phone)
            => await _page.Locator("input[id='Phone']").FillAsync(phone);

        public async Task FillSubjectAsync(string subject)
            => await _page.Locator("input[id='Subject']").FillAsync(subject);

        public async Task FillMessageAsync(string message)
            => await _page.Locator("textarea[id='Message']").FillAsync(message);

        public async Task SubmitInquiryAsync()
            => await _page.Locator("button:has-text('Submit Inquiry')").ClickAsync();

        // ── Result helpers ─────────────────────────────────────────────────────

        /// <summary>Returns the success alert shown after a valid form submission.</summary>
        public ILocator SuccessAlert => _page.Locator(".alert-success");

        /// <summary>Returns the page heading to validate the contact page loaded.</summary>
        public ILocator PageHeading => _page.Locator("h1:has-text('Get in Touch')");
    }
}
