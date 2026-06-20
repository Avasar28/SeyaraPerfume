using Microsoft.Playwright;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Pages
{
    public class CheckoutPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public CheckoutPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{_baseUrl}/Checkout");
        }

        public async Task FillContactInfoAsync(string email, string phone)
        {
            await _page.Locator("input[name='Email']").FillAsync(email);
            await _page.Locator("input[name='Phone']").FillAsync(phone);
        }

        public async Task FillShippingAddressAsync(string firstName, string lastName, string address, string city, string state, string postalCode, string phone)
        {
            await _page.Locator("input[name='ShippingAddress.FirstName']").FillAsync(firstName);
            await _page.Locator("input[name='ShippingAddress.LastName']").FillAsync(lastName);
            await _page.Locator("input[name='ShippingAddress.AddressLine1']").FillAsync(address);
            await _page.Locator("input[name='ShippingAddress.City']").FillAsync(city);
            await _page.Locator("input[name='ShippingAddress.State']").FillAsync(state);
            await _page.Locator("input[name='ShippingAddress.PostalCode']").FillAsync(postalCode);
            await _page.Locator("input[name='ShippingAddress.Phone']").FillAsync(phone);
        }

        public async Task SelectPaymentMethodAsync(string method)
        {
            if (method.ToUpper() == "COD")
            {
                await _page.Locator("#payCOD").CheckAsync();
            }
            else if (method.ToUpper() == "RAZORPAY")
            {
                await _page.Locator("#payRazorpay").CheckAsync();
            }
        }

        public async Task ClickPlaceOrderAsync()
        {
            await _page.Locator("button:has-text('Place Order')").ClickAsync();
        }
    }
}
