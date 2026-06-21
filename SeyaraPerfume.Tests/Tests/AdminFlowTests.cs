using Microsoft.Playwright;
using NUnit.Framework;
using SeyaraPerfume.Tests.Pages;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Tests
{
    [TestFixture]
    public class AdminFlowTests : BaseTest
    {
        [Test]
        public async Task TestAdminOrderLifecycle()
        {
            // 1. Register customer & place an order
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"cust_admin_{timestamp}@example.com";
            string testPassword = "Password123!";

            // Go to register page
            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("AdminFlow");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
            // Unique 10-digit phone to avoid DB unique constraint violations
            string uniquePhone = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();
            await Page.Locator("#Phone").FillAsync(uniquePhone);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // Clear cart
            await Db.ClearCartForUserAsync(testEmail);

            // Add Azure Oud (50ml) to cart
            var productListPage = new ProductListPage(Page, BaseUrl);
            await productListPage.NavigateAsync();
            await productListPage.ClickProductDetailsAsync(1);

            var pdp = new ProductDetailPage(Page);
            await pdp.SelectVolumeAsync("50ml");
            await pdp.ClickAddToShoppingBagAsync();

            // Go to checkout
            var cartPage = new CartPage(Page, BaseUrl);
            await cartPage.NavigateAsync();
            await cartPage.ClickProceedToCheckoutAsync();

            // Fill checkout form
            var checkoutPage = new CheckoutPage(Page, BaseUrl);
            await checkoutPage.FillShippingAddressAsync(
                firstName: "AdminFlow",
                lastName: "User",
                address: "456 Admin St",
                city: "Surat",
                state: "Gujarat",
                postalCode: "395004",
                phone: uniquePhone
            );
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone);
            await checkoutPage.SelectPaymentMethodAsync("COD");
            await checkoutPage.ClickPlaceOrderAsync();

            // Retrieve order number
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout/Confirmation.*"));
            string? orderNumberRaw = await Page.Locator("h5.text-uppercase.fw-bold.text-dark").TextContentAsync();
            string orderNumber = orderNumberRaw?.Trim() ?? string.Empty;
            Assert.That(orderNumber, Does.StartWith("SEYARA-"));

            // Log out customer
            await Page.GotoAsync($"{BaseUrl}/Account/Logout");

            // 2. Login admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Admin.*"));

            // 3. Open admin orders page
            var adminOrderPage = new AdminOrderPage(Page, BaseUrl);
            await adminOrderPage.NavigateAsync();

            // 4. Open latest order & Update order status to Packed
            await adminOrderPage.ClickInvoiceForOrderAsync(orderNumber);
            await adminOrderPage.UpdateOrderStatusAsync("Packed");
            
            // Assert update banner is shown
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();

            // Verify Orders.Status changed in database
            string dbStatus = await Db.GetOrderStatusByOrderNumberAsync(orderNumber);
            Assert.That(dbStatus, Is.EqualTo("Packed"));

            // Logout admin
            await Page.GotoAsync($"{BaseUrl}/Admin/Account/Logout");

            // 5. Login customer again & Verify user side shows updated status
            await Page.GotoAsync($"{BaseUrl}/Account/Login");
            await Page.Locator("#Email").FillAsync(testEmail);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("button:has-text('Sign In')").ClickAsync();

            // Go to My Orders
            var myOrdersPage = new MyOrdersPage(Page, BaseUrl);
            await myOrdersPage.NavigateAsync();

            // Verify order status shows Packed
            string clientSideStatus = await myOrdersPage.GetLatestOrderStatusAsync();
            Assert.That(clientSideStatus, Is.EqualTo("Packed"));
        }
    }
}
