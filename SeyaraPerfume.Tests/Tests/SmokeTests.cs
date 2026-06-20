using Microsoft.Playwright;
using NUnit.Framework;
using SeyaraPerfume.Tests.Pages;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Tests
{
    [TestFixture]
    public class SmokeTests : BaseTest
    {
        [Test]
        public async Task CustomerSide_SmokeTests()
        {
            // 1. Home page opens
            var homePage = new HomePage(Page, BaseUrl);
            await homePage.NavigateAsync();
            await Assertions.Expect(Page.Locator("span.brand-text")).ToHaveTextAsync("SEYARA");

            // 2. Product listing page opens
            var productListPage = new ProductListPage(Page, BaseUrl);
            await productListPage.NavigateAsync();
            await Assertions.Expect(Page.Locator("h1:has-text('Fragrances Catalog')")).ToBeVisibleAsync();

            // 3. Product detail page opens
            await productListPage.ClickProductDetailsAsync(1);
            await Assertions.Expect(Page.Locator("h1:has-text('Seyara Azure Oud')")).ToBeVisibleAsync();

            // 4. Cart page opens
            var cartPage = new CartPage(Page, BaseUrl);
            await cartPage.NavigateAsync();
            await Assertions.Expect(Page.Locator("h1:has-text('Shopping Bag')")).ToBeVisibleAsync();

            // 5. Checkout page opens (redirects to Login since customer is not logged in)
            var checkoutPage = new CheckoutPage(Page, BaseUrl);
            await checkoutPage.NavigateAsync();
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*Account/Login.*"));
        }

        [Test]
        public async Task AdminSide_SmokeTests()
        {
            // 1. Admin login page opens
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await Assertions.Expect(Page.Locator("h2:has-text('SEYARA')")).ToBeVisibleAsync();
            await Assertions.Expect(Page.Locator("text=Management Portal")).ToBeVisibleAsync();

            // 2. Admin login works & Admin dashboard opens
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Admin.*"));
            await Assertions.Expect(Page.Locator("h1:has-text('Dashboard Overview')")).ToBeVisibleAsync();

            // 3. Admin product page opens
            var adminDashboard = new AdminDashboardPage(Page, BaseUrl);
            await adminDashboard.ClickProductsSidebarAsync();
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Admin/Product.*"));
            await Assertions.Expect(Page.Locator("h1:has-text('Products Inventory')")).ToBeVisibleAsync();

            // 4. Admin order page opens
            await adminDashboard.ClickOrdersSidebarAsync();
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Admin/Order.*"));
            await Assertions.Expect(Page.Locator("h1:has-text('Order Management')")).ToBeVisibleAsync();

            // 5. Admin customer page opens
            await adminDashboard.ClickCustomersSidebarAsync();
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Admin/Customer.*"));
            await Assertions.Expect(Page.Locator("h1:has-text('Customer Directory')")).ToBeVisibleAsync();
        }
    }
}
