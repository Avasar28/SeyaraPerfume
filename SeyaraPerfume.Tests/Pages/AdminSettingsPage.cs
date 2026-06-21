using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    /// <summary>
    /// Page Object Model for the Admin Site Settings page (/Admin/Settings).
    /// Covers tab navigation, field interaction, and form submission.
    /// </summary>
    public class AdminSettingsPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public AdminSettingsPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        /// <summary>Navigate directly to the Admin Settings page.</summary>
        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Admin/Settings");
            await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }

        // ── Tab navigation ────────────────────────────────────────────────────

        public async Task ClickBrandingTabAsync()
            => await _page.Locator("#tab-branding").ClickAsync();

        public async Task ClickContactTabAsync()
            => await _page.Locator("#tab-contact").ClickAsync();

        public async Task ClickPaymentTabAsync()
            => await _page.Locator("#tab-payment").ClickAsync();

        public async Task ClickSmtpTabAsync()
            => await _page.Locator("#tab-smtp").ClickAsync();

        public async Task ClickShippingTabAsync()
            => await _page.Locator("#tab-shipping").ClickAsync();

        public async Task ClickContentTabAsync()
            => await _page.Locator("#tab-content").ClickAsync();

        // ── Branding panel helpers ────────────────────────────────────────────

        public async Task FillBrandNameAsync(string name)
            => await _page.Locator("input[id='BrandName']").FillAsync(name);

        public async Task<string> GetBrandNameValueAsync()
            => await _page.Locator("input[id='BrandName']").InputValueAsync();

        // ── Shipping panel helpers ────────────────────────────────────────────

        public async Task FillShippingChargeAsync(string amount)
            => await _page.Locator("input[id='ShippingCharge']").FillAsync(amount);

        public async Task<string> GetShippingChargeValueAsync()
            => await _page.Locator("input[id='ShippingCharge']").InputValueAsync();

        public async Task FillFreeShippingMinAsync(string amount)
            => await _page.Locator("input[id='FreeShippingMinAmount']").FillAsync(amount);

        // ── Form submission ───────────────────────────────────────────────────

        /// <summary>Click the main "Save All Settings" button (submits the whole form).</summary>
        public async Task ClickSaveAllSettingsAsync()
            => await _page.Locator("button:has-text('Save All Settings')").ClickAsync();

        // ── Result helpers ────────────────────────────────────────────────────

        public ILocator SuccessAlert => _page.Locator(".alert-success");
        public ILocator ErrorAlert   => _page.Locator(".alert-danger");
    }
}
