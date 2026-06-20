using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class AdminDashboardPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public AdminDashboardPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Admin");
        }

        public async Task ClickProductsSidebarAsync()
        {
            await _page.Locator("#sidebarMenu a:has-text('Products')").ClickAsync();
        }

        public async Task ClickOrdersSidebarAsync()
        {
            await _page.Locator("#sidebarMenu a:has-text('Orders')").ClickAsync();
        }

        public async Task ClickCustomersSidebarAsync()
        {
            await _page.Locator("#sidebarMenu a:has-text('Customers')").ClickAsync();
        }

        public async Task ClickLogoutAsync()
        {
            await _page.Locator("#sidebarMenu a:has-text('Logout')").ClickAsync();
        }
    }
}
