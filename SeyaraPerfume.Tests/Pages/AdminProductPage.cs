using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class AdminProductPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public AdminProductPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Admin/Product");
        }

        public async Task ClickAddNewPerfumeAsync()
        {
            await _page.Locator("a:has-text('Add New Perfume')").ClickAsync();
        }
    }
}
