using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class AdminOrderPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public AdminOrderPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Admin/Order");
        }

        public async Task ClickInvoiceForLatestOrderAsync()
        {
            // Click the Invoice button for the very first order in the table
            await _page.Locator(".table tbody tr:first-child a:has-text('Invoice')").ClickAsync();
        }

        public async Task ClickInvoiceForOrderAsync(string orderNumber)
        {
            // Find row containing orderNumber and click its Invoice link
            await _page.Locator($".table tbody tr:has-text('{orderNumber}') a:has-text('Invoice')").ClickAsync();
        }

        public async Task UpdateOrderStatusAsync(string status)
        {
            // Select status in drop-down list
            await _page.Locator("select[name='status']").SelectOptionAsync(new[] { status });
            // Click Apply Status Change button
            await _page.Locator("button:has-text('Apply Status Change')").ClickAsync();
        }

        public async Task UpdatePaymentStatusAsync(string paymentStatus)
        {
            // Select payment status
            await _page.Locator("select[name='paymentStatus']").SelectOptionAsync(new[] { paymentStatus });
            // Click Apply Payment Change button
            await _page.Locator("button:has-text('Apply Payment Change')").ClickAsync();
        }
    }
}
