using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class ProductDetailPage
    {
        private readonly IPage _page;

        public ProductDetailPage(IPage page)
        {
            _page = page;
        }

        public async Task SelectVolumeAsync(string size)
        {
            // Click size selection badge
            await _page.Locator($".pdp-size-options .size-badge:has-text('{size}')").ClickAsync();
        }

        public async Task SetQuantityAsync(int quantity)
        {
            // Since input is read-only, we can trigger the click buttons
            var currentQtyLocator = _page.Locator(".qty-selector .qty-input");
            string currentValText = await currentQtyLocator.InputValueAsync();
            int currentVal = int.TryParse(currentValText, out int result) ? result : 1;

            while (currentVal < quantity)
            {
                await _page.Locator(".qty-selector button[data-action='plus']").ClickAsync();
                currentVal++;
            }

            while (currentVal > quantity)
            {
                await _page.Locator(".qty-selector button[data-action='minus']").ClickAsync();
                currentVal--;
            }
        }

        public async Task ClickAddToShoppingBagAsync()
        {
            await _page.Locator("button:has-text('Add to Shopping Bag')").ClickAsync();
        }

        public async Task ClickBuyItNowAsync()
        {
            await _page.Locator("button:has-text('Buy It Now')").ClickAsync();
        }
    }
}
