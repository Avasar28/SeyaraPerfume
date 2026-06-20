using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class ProductListPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public ProductListPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Product");
        }

        public async Task ClickProductDetailsAsync(int productId)
        {
            // Locate View Details inside specific product card
            await _page.Locator($"#product-card-{productId} a:has-text('View Details')").First.ClickAsync();
        }

        public async Task ClickAddProductToBagAsync(int productId)
        {
            // Click Add to Bag form submit inside product card
            await _page.Locator($"#product-card-{productId} button:has-text('Add to Bag')").First.ClickAsync();
        }

        public async Task SelectProductSizeAsync(int productId, string size)
        {
            // Click size badge (e.g., '50ml', '100ml') on the product card
            await _page.Locator($"#product-card-{productId} .size-badge:has-text('{size}')").First.ClickAsync();
        }
    }
}
