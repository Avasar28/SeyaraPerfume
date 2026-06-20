using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class AdminLoginPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public AdminLoginPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Admin/Account/Login");
        }

        public async Task LoginAsync(string username, string password)
        {
            await _page.Locator("#username").FillAsync(username);
            await _page.Locator("#password").FillAsync(password);
            await _page.Locator("button:has-text('Authenticate')").ClickAsync();
        }
    }
}
