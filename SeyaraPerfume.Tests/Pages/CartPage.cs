using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class CartPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public CartPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Cart");
        }

        public async Task ClickProceedToCheckoutAsync()
        {
            await _page.Locator("a:has-text('Proceed to Checkout')").ClickAsync();
        }

        public async Task RemoveFirstItemAsync()
        {
            // Click the delete bin icon in table body
            await _page.Locator(".table tbody button[title='Remove Item']").First.ClickAsync();
        }

        public async Task<string> GetTotalAmountAsync()
        {
            // Read grand total text display
            var content = await _page.Locator(".d-flex.justify-content-between.fs-5.fw-bold span.text-gold").TextContentAsync();
            return content ?? string.Empty;
        }
    }
}
