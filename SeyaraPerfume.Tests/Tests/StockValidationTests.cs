using Microsoft.Playwright;
using NUnit.Framework;
using SeyaraPerfume.Tests.Pages;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Tests
{
    [TestFixture]
    public class StockValidationTests : BaseTest
    {
        [Test]
        public async Task TestStockFulfillmentAndRestoration()
        {
            // 1. Get current stock from ProductSizes table
            int initialStock = await Db.GetStockQuantityAsync(1, "50ml");

            // Register a customer
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"cust_stock_{timestamp}@example.com";
            string testPassword = "Password123!";
            string uniquePhone = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();

            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("StockFlow");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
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

            // Place order with quantity 1
            var checkoutPage = new CheckoutPage(Page, BaseUrl);
            await checkoutPage.FillShippingAddressAsync(
                firstName: "StockFlow",
                lastName: "User",
                address: "789 Stock Road",
                city: "Mumbai",
                state: "Maharashtra",
                postalCode: "400001",
                phone: uniquePhone
            );
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone);
            await checkoutPage.SelectPaymentMethodAsync("COD");
            await checkoutPage.ClickPlaceOrderAsync();

            // Verify order success confirmation
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout/Confirmation.*"));

            // 2. Verify stock is reduced by 1
            int stockAfterOrder = await Db.GetStockQuantityAsync(1, "50ml");
            Assert.That(stockAfterOrder, Is.EqualTo(initialStock - 1));

            // Extract order numbers
            int latestOrderId = await Db.GetLatestOrderIdAsync();
            string orderNumber = await Db.GetLatestOrderNumberAsync();

            // Log out customer
            await Page.GotoAsync($"{BaseUrl}/Account/Logout");

            // Log in as admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Admin.*"));

            // 3. Cancel order from admin
            var adminOrderPage = new AdminOrderPage(Page, BaseUrl);
            await adminOrderPage.NavigateAsync();
            await adminOrderPage.ClickInvoiceForOrderAsync(orderNumber);
            await adminOrderPage.UpdateOrderStatusAsync("Cancelled");

            // Verify update alert is visible
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();

            // Verify order status is Cancelled in database
            string cancelledStatus = await Db.GetOrderStatusAsync(latestOrderId);
            Assert.That(cancelledStatus, Is.EqualTo("Cancelled"));

            // 4. Verify stock is restored by 1
            int stockAfterCancel = await Db.GetStockQuantityAsync(1, "50ml");
            Assert.That(stockAfterCancel, Is.EqualTo(initialStock));

            // 5. Ensure cancelling same order again does not restore stock twice
            // Trigger sp_UpdateOrderStatus directly with status Cancelled
            await Db.UpdateOrderStatusDirectAsync(latestOrderId, "Cancelled");

            // Assert stock is NOT incremented a second time
            int stockAfterDuplicateCancel = await Db.GetStockQuantityAsync(1, "50ml");
            Assert.That(stockAfterDuplicateCancel, Is.EqualTo(initialStock));
        }
    }
}
