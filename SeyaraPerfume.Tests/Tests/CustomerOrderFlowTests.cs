using Microsoft.Playwright;
using NUnit.Framework;
using SeyaraPerfume.Tests.Pages;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Tests
{
    [TestFixture]
    public class CustomerOrderFlowTests : BaseTest
    {
        [Test]
        public async Task TestCustomerOrderFlow()
        {
            // 1. Register customer
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"customer_{timestamp}@example.com";
            string testPassword = "Password123!";

            // Go to register page
            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("Test");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
            // Unique 10-digit phone to avoid DB unique constraint violations
            string uniquePhone = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();
            await Page.Locator("#Phone").FillAsync(uniquePhone);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // After registration, it redirects to Home
            await Assertions.Expect(Page).ToHaveURLAsync($"{BaseUrl}/");
            // Main menu layout shows name: Test
            await Assertions.Expect(Page.Locator("header nav")).ToContainTextAsync("Test");

            // Clean test cart data for test user before starting order test (requirement 3)
            await Db.ClearCartForUserAsync(testEmail);

            // 2. Open product listing
            var productListPage = new ProductListPage(Page, BaseUrl);
            await productListPage.NavigateAsync();

            // 3. Open product detail
            await productListPage.ClickProductDetailsAsync(1); // Seyara Azure Oud

            // 4. Select size 50ml
            var pdp = new ProductDetailPage(Page);
            await pdp.SelectVolumeAsync("50ml");

            // 5. Add product to cart
            await pdp.ClickAddToShoppingBagAsync();

            // 6. Open cart
            var cartPage = new CartPage(Page, BaseUrl);
            await cartPage.NavigateAsync();
            await Assertions.Expect(Page.Locator("h1:has-text('Shopping Bag')")).ToBeVisibleAsync();

            // 7. Go to checkout
            await cartPage.ClickProceedToCheckoutAsync();
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout.*"));

            // 8. Fill checkout form
            var checkoutPage = new CheckoutPage(Page, BaseUrl);
            await checkoutPage.FillShippingAddressAsync(
                firstName: "Test",
                lastName: "User",
                address: "123 Luxury Avenue",
                city: "Mumbai",
                state: "Maharashtra",
                postalCode: "400001",
                phone: "9876543210"
            );
            
            // Check if phone or email is missing
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone);
            await checkoutPage.SelectPaymentMethodAsync("COD");

            // 9. Click Place Order
            await checkoutPage.ClickPlaceOrderAsync();

            // 10. Verify order success page
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout/Confirmation.*"));
            await Assertions.Expect(Page.Locator("h1:has-text('Order Confirmed')")).ToBeVisibleAsync();

            // Extract order number from confirmation page
            string? orderNumberRaw = await Page.Locator("h5.text-uppercase.fw-bold.text-dark").TextContentAsync();
            string orderNumber = orderNumberRaw?.Trim() ?? string.Empty;
            Assert.That(orderNumber, Does.StartWith("SEYARA-"));

            // 11. Verify order exists in database
            string latestDbOrderNumber = await Db.GetLatestOrderNumberAsync();
            Assert.That(latestDbOrderNumber, Is.EqualTo(orderNumber));

            int latestOrderId = await Db.GetLatestOrderIdAsync();
            string orderStatus = await Db.GetOrderStatusAsync(latestOrderId);
            Assert.That(orderStatus, Is.EqualTo("Confirmed"));

            // Verify OrderItems are created (1 item added in flow)
            int orderItemsCount = await Db.GetOrderItemCountAsync(latestOrderId);
            Assert.That(orderItemsCount, Is.EqualTo(1));

            // Verify cart is cleared after order
            int cartItemsCount = await Db.GetCartItemCountAsync(testEmail);
            Assert.That(cartItemsCount, Is.EqualTo(0));
        }
    }
}
