using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class MyOrdersPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public MyOrdersPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Account/Orders");
        }

        public async Task<string> GetLatestOrderStatusAsync()
        {
            // Read first cell badge status text
            var badgeText = await _page.Locator(".table tbody tr:first-child td:nth-child(4) span").TextContentAsync();
            return badgeText?.Trim() ?? string.Empty;
        }

        public async Task ClickLatestOrderDetailsAsync()
        {
            // Click Details button for latest order
            await _page.Locator(".table tbody tr:first-child a:has-text('Details')").ClickAsync();
        }
    }
}
