using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class HomePage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public HomePage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync(_baseUrl);
        }

        public async Task ClickShopLinkAsync()
        {
            // Click the 'Shop' link in the main navigation
            await _page.Locator("header nav a:has-text('Shop')").ClickAsync();
        }

        public async Task ClickLoginLinkAsync()
        {
            // Click the profile/login person icon in utility navbar
            await _page.Locator("header nav a[title='Login']").ClickAsync();
        }

        public async Task ClickCartLinkAsync()
        {
            // Click the shopping bag icon in utility navbar
            await _page.Locator("header nav a[title='Shopping Cart']").ClickAsync();
        }
    }
}
