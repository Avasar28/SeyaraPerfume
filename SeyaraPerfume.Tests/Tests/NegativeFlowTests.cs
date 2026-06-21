using Microsoft.Playwright;
using NUnit.Framework;
using SeyaraPerfume.Tests.Pages;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Tests
{
    [TestFixture]
    public class NegativeFlowTests : BaseTest
    {
        [Test]
        public async Task TestInvalidCustomerLogin()
        {
            await Page.GotoAsync($"{BaseUrl}/Account/Login");
            await Page.Locator("#Email").FillAsync("invalid_customer@example.com");
            await Page.Locator("#Password").FillAsync("WrongPassword123!");
            await Page.Locator("button:has-text('Sign In')").ClickAsync();

            // Verify login fails (stays on login page, shows error)
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*Account/Login.*"));
            var errorAlert = Page.Locator(".validation-summary-errors");
            await Assertions.Expect(errorAlert).ToContainTextAsync("Invalid email or password.");
        }

        [Test]
        public async Task TestInvalidAdminLogin()
        {
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("wrongadmin@seyara.com", "WrongPass123");

            // Verify login fails (stays on admin login page, shows error)
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*Admin/Account/Login.*"));
            await Assertions.Expect(Page.Locator(".alert-danger")).ToBeVisibleAsync();

            // Verify dashboard is not accessible
            await Page.GotoAsync($"{BaseUrl}/Admin/Dashboard");
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*Admin/Account/Login.*"));
        }

        [Test]
        public async Task TestEmptyCartCheckout()
        {
            // Register a unique customer
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"neg_empty_cart_{timestamp}@example.com";
            string testPassword = "Password123!";
            // Generate unique 10-digit phone from ticks to avoid DB unique constraint violations
            string uniquePhone = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();

            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("EmptyCart");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
            await Page.Locator("#Phone").FillAsync(uniquePhone);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // Redirection to home page is asserted
            await Assertions.Expect(Page).ToHaveURLAsync($"{BaseUrl}/");

            // Clear cart from database
            await Db.ClearCartForUserAsync(testEmail);

            // Try to open checkout
            await Page.GotoAsync($"{BaseUrl}/Checkout");

            // Verify checkout is blocked or redirected to cart
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Cart.*"));

            // Verify no order is created
            int orderCount = await Db.GetOrderCountForUserAsync(testEmail);
            Assert.That(orderCount, Is.EqualTo(0));
        }

        [Test]
        public async Task TestOutOfStockProduct_ShouldPreventPurchase()
        {
            // 1. Get original stock
            int originalStock = await Db.GetStockQuantityAsync(1, "50ml");

            try
            {
                // Register customer
                string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                string testEmail = $"neg_stock_{timestamp}@example.com";
                string testPassword = "Password123!";
                string uniquePhone2 = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();

                await Page.GotoAsync($"{BaseUrl}/Account/Register");
                await Page.Locator("#FirstName").FillAsync("NoStock");
                await Page.Locator("#LastName").FillAsync("User");
                await Page.Locator("#Email").FillAsync(testEmail);
                await Page.Locator("#Phone").FillAsync(uniquePhone2);
                await Page.Locator("#Password").FillAsync(testPassword);
                await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
                await Page.Locator("button:has-text('Create Account')").ClickAsync();

                // Clear customer cart
                await Db.ClearCartForUserAsync(testEmail);

                // Open PDP for Azure Oud and add to bag while in stock
                await Page.GotoAsync($"{BaseUrl}/Product/Details/1");
                var pdp = new ProductDetailPage(Page);
                await pdp.SelectVolumeAsync("50ml");
                await pdp.ClickAddToShoppingBagAsync();

                // 2. Set stock to 0 after it is in the cart
                await Db.SetStockQuantityAsync(1, "50ml", 0);

                // Cart Page -> Proceed to Checkout
                var cartPage = new CartPage(Page, BaseUrl);
                await cartPage.NavigateAsync();
                await cartPage.ClickProceedToCheckoutAsync();

                // Checkout Page
                var checkoutPage = new CheckoutPage(Page, BaseUrl);
                await checkoutPage.FillShippingAddressAsync(
                    firstName: "NoStock",
                    lastName: "User",
                    address: "000 Out Of Stock Lane",
                    city: "Mumbai",
                    state: "Maharashtra",
                    postalCode: "400001",
                    phone: uniquePhone2
                );
                await Page.Locator("input[name='Phone']").FillAsync(uniquePhone2);
                await checkoutPage.SelectPaymentMethodAsync("COD");
                await checkoutPage.ClickPlaceOrderAsync();

                // Verify order cannot be placed (shows error message)
                var errorAlert = Page.Locator(".alert-danger");
                await Assertions.Expect(errorAlert).ToBeVisibleAsync();
                await Assertions.Expect(errorAlert).ToContainTextAsync("is out of stock");

                // Verify stock did not go negative (should remain 0)
                int currentStock = await Db.GetStockQuantityAsync(1, "50ml");
                Assert.That(currentStock, Is.EqualTo(0));

                // Verify no order was created
                int orderCount = await Db.GetOrderCountForUserAsync(testEmail);
                Assert.That(orderCount, Is.EqualTo(0));
            }
            finally
            {
                // Restore original stock
                await Db.SetStockQuantityAsync(1, "50ml", originalStock);
            }
        }

        [Test]
        public async Task TestDuplicateOrderNumberSafety()
        {
            // Register customer
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"neg_duplicate_{timestamp}@example.com";
            string testPassword = "Password123!";
            string uniquePhone3 = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();

            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("Duplicate");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
            await Page.Locator("#Phone").FillAsync(uniquePhone3);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // Place Order 1
            await Page.GotoAsync($"{BaseUrl}/Product/Details/1");
            var pdp = new ProductDetailPage(Page);
            await pdp.SelectVolumeAsync("50ml");
            await pdp.ClickAddToShoppingBagAsync();

            var cartPage = new CartPage(Page, BaseUrl);
            await cartPage.NavigateAsync();
            await cartPage.ClickProceedToCheckoutAsync();

            var checkoutPage = new CheckoutPage(Page, BaseUrl);
            await checkoutPage.FillShippingAddressAsync(
                firstName: "Duplicate",
                lastName: "User",
                address: "123 Duplicate St",
                city: "Mumbai",
                state: "Maharashtra",
                postalCode: "400001",
                phone: uniquePhone3
            );
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone3);
            await checkoutPage.SelectPaymentMethodAsync("COD");
            await checkoutPage.ClickPlaceOrderAsync();

            // Verify order 1 placed
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout/Confirmation.*"));
            string? orderNum1Raw = await Page.Locator("h5.text-uppercase.fw-bold.text-dark").TextContentAsync();
            string orderNum1 = orderNum1Raw?.Trim() ?? string.Empty;
            Assert.That(orderNum1, Does.StartWith("SEYARA-"));

            // Place Order 2
            await Page.GotoAsync($"{BaseUrl}/Product/Details/1");
            await pdp.SelectVolumeAsync("50ml");
            await pdp.ClickAddToShoppingBagAsync();

            await cartPage.NavigateAsync();
            await cartPage.ClickProceedToCheckoutAsync();

            await checkoutPage.FillShippingAddressAsync(
                firstName: "Duplicate",
                lastName: "User",
                address: "123 Duplicate St",
                city: "Mumbai",
                state: "Maharashtra",
                postalCode: "400001",
                phone: uniquePhone3
            );
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone3);
            await checkoutPage.SelectPaymentMethodAsync("COD");
            await checkoutPage.ClickPlaceOrderAsync();

            // Verify order 2 placed
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout/Confirmation.*"));
            string? orderNum2Raw = await Page.Locator("h5.text-uppercase.fw-bold.text-dark").TextContentAsync();
            string orderNum2 = orderNum2Raw?.Trim() ?? string.Empty;
            Assert.That(orderNum2, Does.StartWith("SEYARA-"));

            // Assert that they are different
            Assert.That(orderNum1, Is.Not.EqualTo(orderNum2));

            // Verify both exist in DB
            int customerOrdersCount = await Db.GetOrderCountForUserAsync(testEmail);
            Assert.That(customerOrdersCount, Is.EqualTo(2));
        }

        [Test]
        public async Task TestCancelAlreadyCancelledOrder_ShouldNotRestoreStockTwice()
        {
            // Get current stock
            int initialStock = await Db.GetStockQuantityAsync(1, "50ml");

            // Register customer
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"neg_cancel_{timestamp}@example.com";
            string testPassword = "Password123!";
            string uniquePhone4 = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();

            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("Cancel");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
            await Page.Locator("#Phone").FillAsync(uniquePhone4);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // Clear customer cart
            await Db.ClearCartForUserAsync(testEmail);

            // Order product
            await Page.GotoAsync($"{BaseUrl}/Product/Details/1");
            var pdp = new ProductDetailPage(Page);
            await pdp.SelectVolumeAsync("50ml");
            await pdp.ClickAddToShoppingBagAsync();

            var cartPage = new CartPage(Page, BaseUrl);
            await cartPage.NavigateAsync();
            await cartPage.ClickProceedToCheckoutAsync();

            var checkoutPage = new CheckoutPage(Page, BaseUrl);
            await checkoutPage.FillShippingAddressAsync(
                firstName: "Cancel",
                lastName: "User",
                address: "123 Cancel Rd",
                city: "Mumbai",
                state: "Maharashtra",
                postalCode: "400001",
                phone: uniquePhone4
            );
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone4);
            await checkoutPage.SelectPaymentMethodAsync("COD");
            await checkoutPage.ClickPlaceOrderAsync();

            // Verify confirmation
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/Checkout/Confirmation.*"));
            int latestOrderId = await Db.GetLatestOrderIdAsync();
            string orderNumber = await Db.GetLatestOrderNumberAsync();

            // Log out customer
            await Page.GotoAsync($"{BaseUrl}/Account/Logout");

            // Log in as admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            // Cancel order once from Admin
            var adminOrderPage = new AdminOrderPage(Page, BaseUrl);
            await adminOrderPage.NavigateAsync();
            await adminOrderPage.ClickInvoiceForOrderAsync(orderNumber);
            await adminOrderPage.UpdateOrderStatusAsync("Cancelled");

            // Verify order status is Cancelled
            string status1 = await Db.GetOrderStatusAsync(latestOrderId);
            Assert.That(status1, Is.EqualTo("Cancelled"));

            // Capture restored stock
            int stockAfterCancel = await Db.GetStockQuantityAsync(1, "50ml");
            Assert.That(stockAfterCancel, Is.EqualTo(initialStock));

            // Cancel it again via DB
            await Db.UpdateOrderStatusDirectAsync(latestOrderId, "Cancelled");

            // Verify stock remains same
            int stockAfterSecondCancel = await Db.GetStockQuantityAsync(1, "50ml");
            Assert.That(stockAfterSecondCancel, Is.EqualTo(stockAfterCancel));
        }

        [Test]
        public async Task TestUnauthorizedAdminAccessRedirectsToLogin()
        {
            // Make sure we are logged out (session clear)
            await Page.GotoAsync($"{BaseUrl}/Account/Logout");
            
            // Try to open admin dashboard
            await Page.GotoAsync($"{BaseUrl}/Admin/Dashboard");

            // Verify redirected to admin login page
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*Admin/Account/Login.*"));
        }

        [Test]
        public async Task TestUnauthorizedCustomerOrderAccessRedirectsToLogin()
        {
            // Logout
            await Page.GotoAsync($"{BaseUrl}/Account/Logout");

            // Try to open customer orders
            await Page.GotoAsync($"{BaseUrl}/Account/Orders");

            // Verify redirected to login page
            await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*Account/Login.*"));
        }
    }
}
