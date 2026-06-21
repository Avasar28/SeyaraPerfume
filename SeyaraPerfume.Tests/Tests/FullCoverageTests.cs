using Microsoft.Playwright;
using NUnit.Framework;
using SeyaraPerfume.Tests.Pages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
// NOTE: AdminSettingsPage and ContactUsPage are in the same SeyaraPerfume.Tests.Pages namespace

namespace SeyaraPerfume.Tests.Tests
{
    [TestFixture]
    public class FullCoverageTests : BaseTest
    {
        private readonly List<string> _cleanupEmails = new();
        private readonly List<string> _cleanupProducts = new();
        private readonly List<string> _cleanupInquiryEmails = new();

        [TearDown]
        public async Task TestCleanup()
        {
            // Clean up registered test customers
            foreach (var email in _cleanupEmails)
            {
                try
                {
                    await Db.DeleteCustomerByEmailAsync(email);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to clean up test customer '{email}': {ex.Message}");
                }
            }
            _cleanupEmails.Clear();

            // Clean up test products
            foreach (var prodName in _cleanupProducts)
            {
                try
                {
                    await Db.DeleteProductByNameAsync(prodName);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to clean up test product '{prodName}': {ex.Message}");
                }
            }
            _cleanupProducts.Clear();

            // Clean up test inquiries
            foreach (var email in _cleanupInquiryEmails)
            {
                try
                {
                    await Db.DeleteInquiriesByEmailAsync(email);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to clean up test inquiries for '{email}': {ex.Message}");
                }
            }
            _cleanupInquiryEmails.Clear();
        }

        // =========================================================================
        // CUSTOMER SIDE CATALOG SEARCH, FILTER, AND SORT
        // =========================================================================

        [Test]
        public async Task TestCatalog_SearchFilterAndSort()
        {
            var productListPage = new ProductListPage(Page, BaseUrl);
            await productListPage.NavigateAsync();

            // 1. Search validation (Search "Oud" and verify matching products)
            var searchInput = Page.Locator("#desktopFilterForm .search-input");
            await searchInput.FillAsync("Oud");
            // Wait for dynamic AJAX debounced fetch (450ms)
            await Page.WaitForTimeoutAsync(1000);

            var productTitles = await Page.Locator(".card-title.fw-bold").AllTextContentsAsync();
            Assert.That(productTitles.Count, Is.GreaterThan(0), "No products matched the search query 'Oud'");
            foreach (var title in productTitles)
            {
                Assert.That(title, Does.Contain("Oud").IgnoreCase, $"Search result '{title}' does not contain 'Oud'");
            }

            // Reset search input
            await searchInput.FillAsync("");
            await Page.WaitForTimeoutAsync(1000);

            // 2. Category / Gender filter validation (Check "Men" gender category)
            await Page.Locator("#genderMen").CheckAsync();
            await Page.WaitForTimeoutAsync(1000);

            // Verify displayed products on the page belong to Men catalog
            // Azure Oud is Unisex, Saffron Dusk is Men. Let's make sure we find products.
            var menProductTitles = await Page.Locator(".card-title.fw-bold").AllTextContentsAsync();
            Assert.That(menProductTitles.Count, Is.GreaterThan(0), "No products displayed for Men category");

            // Reset gender filter
            await Page.Locator("#genderAll").CheckAsync();
            await Page.WaitForTimeoutAsync(1000);

            // 3. Sorting validation (Sort by Price: Low to High)
            await Page.Locator("#sortBy").SelectOptionAsync(new[] { "PriceLowHigh" });
            await Page.WaitForTimeoutAsync(1000);

            var priceStrings = await Page.Locator(".fw-bold.text-dark:has-text('₹')").AllTextContentsAsync();
            var prices = priceStrings
                .Select(p => p.Replace("₹", "").Trim())
                .Select(p => decimal.TryParse(p, out var d) ? d : 0m)
                .Where(p => p > 0m)
                .ToList();

            Assert.That(prices.Count, Is.GreaterThan(1), "Insufficient products to validate sorting");
            for (int i = 0; i < prices.Count - 1; i++)
            {
                Assert.That(prices[i], Is.LessThanOrEqualTo(prices[i + 1]), "Prices are not sorted in ascending order");
            }
        }

        // =========================================================================
        // PRODUCT DETAIL PAGE VALIDATION
        // =========================================================================

        [Test]
        public async Task TestProductDetailPage_Validation()
        {
            // Open Details for Product Id 1 (Seyara Azure Oud)
            await Page.GotoAsync($"{BaseUrl}/Product/Details/1");

            // Validate main product image exists and has valid source
            var mainImage = Page.Locator("#main-product-image");
            await Assertions.Expect(mainImage).ToBeVisibleAsync();
            string? imageSrc = await mainImage.GetAttributeAsync("src");
            Assert.That(imageSrc, Is.Not.Null);

            // Check that price is displayed and matches expected range
            // Actual element: <span id="details-sale-price" class="text-gold fw-bold fs-3">₹@sale50</span>
            var priceLocator = Page.Locator("#details-sale-price");
            await Assertions.Expect(priceLocator).ToBeVisibleAsync();
            string? priceText = await priceLocator.TextContentAsync();
            Assert.That(priceText, Does.Contain("₹"));

            // Validate size options are available
            // Actual element: <span class="size-badge active"> (not .btn-outline-gold)
            var sizeOptions = await Page.Locator(".size-badge").AllTextContentsAsync();
            Assert.That(sizeOptions.Count, Is.GreaterThan(0), "No product size options found");
            Assert.That(sizeOptions.Any(s => s.Contains("50ml")), Is.True, "50ml size badge not found");
        }

        // =========================================================================
        // CART QUANTITY AND ITEM REMOVAL
        // =========================================================================

        [Test]
        public async Task TestCartPage_QuantityAndRemoval()
        {
            // Add a product to cart first
            await Page.GotoAsync($"{BaseUrl}/Product/Details/1");
            var pdp = new ProductDetailPage(Page);
            await pdp.SelectVolumeAsync("50ml");
            await pdp.ClickAddToShoppingBagAsync();

            // Open Cart
            var cartPage = new CartPage(Page, BaseUrl);
            await cartPage.NavigateAsync();

            // Read initial total
            string totalTextInitial = await cartPage.GetTotalAmountAsync();
            decimal totalInitial = decimal.Parse(totalTextInitial.Replace("₹", "").Trim());

            // 1. Cart Quantity Increase
            await Page.Locator(".qty-selector button:has(.bi-plus)").First.ClickAsync();
            // Wait for postback reload
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

            string totalTextIncreased = await cartPage.GetTotalAmountAsync();
            decimal totalIncreased = decimal.Parse(totalTextIncreased.Replace("₹", "").Trim());
            Assert.That(totalIncreased, Is.GreaterThan(totalInitial), "Cart total did not increase after quantity increment");

            // 2. Cart Quantity Decrease
            await Page.Locator(".qty-selector button:has(.bi-minus)").First.ClickAsync();
            // Wait for postback reload
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

            string totalTextDecreased = await cartPage.GetTotalAmountAsync();
            decimal totalDecreased = decimal.Parse(totalTextDecreased.Replace("₹", "").Trim());
            Assert.That(totalDecreased, Is.EqualTo(totalInitial), "Cart total did not revert after quantity decrement");

            // 3. Cart Item Removal
            await cartPage.RemoveFirstItemAsync();
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

            // Assert cart is empty
            await Assertions.Expect(Page.Locator("h4:has-text('Your Bag is Empty')")).ToBeVisibleAsync();
        }

        // =========================================================================
        // ACCOUNT PROFILE AND ADDRESS UPDATES
        // =========================================================================

        [Test]
        public async Task TestProfile_AddressAndForgotPwdLink()
        {
            // 1. Register a test user
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"profile_test_{timestamp}@example.com";
            string testPassword = "Password123!";
            _cleanupEmails.Add(testEmail);

            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("Profile");
            await Page.Locator("#LastName").FillAsync("Test");
            await Page.Locator("#Email").FillAsync(testEmail);
            // Unique 10-digit phone to avoid DB unique constraint violations
            string uniquePhone = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();
            await Page.Locator("#Phone").FillAsync(uniquePhone);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // 2. Verify Profile Page loads and displays registered information
            await Page.GotoAsync($"{BaseUrl}/Account/Profile");
            await Assertions.Expect(Page.Locator("h5:has-text('Personal Details')")).ToBeVisibleAsync();
            await Assertions.Expect(Page.Locator("span:has-text('profile_test_')")).ToBeVisibleAsync();

            // 3. Address Update validation
            await Page.Locator("input[name='FirstName']").FillAsync("UpdatedFirst");
            await Page.Locator("input[name='LastName']").FillAsync("UpdatedLast");
            await Page.Locator("input[name='AddressLine1']").FillAsync("123 Testing Blvd");
            await Page.Locator("input[name='City']").FillAsync("Ahmadabad");
            await Page.Locator("input[name='State']").FillAsync("Gujarat");
            await Page.Locator("input[name='PostalCode']").FillAsync("380001");
            await Page.Locator("input[name='Phone']").FillAsync(uniquePhone);
            await Page.Locator("select[name='Country']").SelectOptionAsync(new[] { "India" });

            await Page.Locator("button:has-text('Save Address')").ClickAsync();

            // Verify success toast/message is shown
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();
            await Assertions.Expect(Page.Locator("p.small:has-text('123 Testing Blvd')")).ToBeVisibleAsync();

            // 4. Log out and Validate Login page anchors
            await Page.GotoAsync($"{BaseUrl}/Account/Logout");
            await Page.GotoAsync($"{BaseUrl}/Account/Login");
            var forgotPwdLink = Page.Locator("a:has-text('Forgot?')");
            await Assertions.Expect(forgotPwdLink).ToBeVisibleAsync();
            string? href = await forgotPwdLink.GetAttributeAsync("href");
            Assert.That(href, Is.EqualTo("#").Or.Contain("javascript:void").Or.EqualTo("/Account/ForgotPassword"), "Forgot Password link should be placeholder or point to forgot password page.");
        }

        // =========================================================================
        // ADMIN PRODUCT CRUD AND STATUS TOGGLES
        // =========================================================================

        [Test]
        public async Task TestAdmin_ProductCRUDAndToggles()
        {
            Page.Dialog += async (_, dialog) => {
                Console.WriteLine($"[DIALOG LOG] Type: {dialog.Type}, Message: {dialog.Message}");
                if (dialog.Type == "alert" || dialog.Type == "confirm")
                {
                    await dialog.AcceptAsync();
                }
            };

            // Login admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            // Open Admin Products
            var adminDashboard = new AdminDashboardPage(Page, BaseUrl);
            await adminDashboard.ClickProductsSidebarAsync();

            // 1. Add Product
            await Page.Locator("a:has-text('Add New Perfume')").ClickAsync();

            string testProductName = $"E2E Test Perfume {DateTime.Now.Ticks}";
            _cleanupProducts.Add(testProductName);

            await Page.Locator("#Name").FillAsync(testProductName);
            await Page.Locator("#InspiredBy").FillAsync("E2E Inspired Scent");
            await Page.Locator("#ProductBadge").FillAsync("New E2E");
            await Page.Locator("#ShortDescription").FillAsync("Short description of E2E test perfume.");
            await Page.Locator("#Description").FillAsync("Detailed narrative storytelling for E2E product test.");
            await Page.Locator("#NotesTop").FillAsync("Mint, Lavender");
            await Page.Locator("#NotesHeart").FillAsync("Jasmine, Honey");
            await Page.Locator("#NotesBase").FillAsync("Vanilla, Patchouli");
            await Page.Locator("#Sku50").FillAsync("E2E-TEST-50");
            await Page.Locator("#OriginalPrice50").FillAsync("1999.00");
            await Page.Locator("#Price50").FillAsync("1599.00");
            await Page.Locator("#Stock50").FillAsync("85");
            await Page.Locator("#Sku100").FillAsync("E2E-TEST-100");
            await Page.Locator("#OriginalPrice100").FillAsync("2999.00");
            await Page.Locator("#Price100").FillAsync("2599.00");
            await Page.Locator("#Stock100").FillAsync("85");
            await Page.Locator("select[name='CategoryId']").SelectOptionAsync(new[] { "3" }); // Unisex category
            await Page.Locator("select[name='GenderType']").SelectOptionAsync(new[] { "Unisex" });
            await Page.Locator("input[name='ImageUrl']").FillAsync("/images/products/azure-oud-1.jpg");
            await Page.Locator("#SeoTitle").FillAsync("E2E Test Seo Title");
            await Page.Locator("#SeoDescription").FillAsync("E2E Test Seo Description");

            // Submit product
            await Page.Locator("button:has-text('Save Product')").ClickAsync();

            // Verify success alert and DB existence
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();
            bool dbExists = await Db.GetProductExistsByNameAsync(testProductName);
            Assert.That(dbExists, Is.True, "Created product was not found in the database");

            // 2. Edit Product
            var productRow = Page.Locator($"tr:has-text('{testProductName}')");
            await productRow.Locator("a[title='Edit']").ClickAsync();

            // Edit price and name
            string updatedProductName = testProductName + " (Updated)";
            _cleanupProducts.Add(updatedProductName); // add both for clean teardown

            await Page.Locator("#Name").FillAsync(updatedProductName);
            await Page.Locator("#Price50").FillAsync("1799.00");

            // The Edit GET action loads product from DB but several fields (CategoryId, ImageUrl,
            // SeoTitle, SeoDescription, InspiredBy, ProductBadge) may be empty if not persisted
            // by sp_AddProduct or not joined back from sub-tables. Fill all [Required] fields.

            // InspiredBy and ProductBadge are [Required] but NOT saved by sp_AddProduct
            var inspiredByInput = Page.Locator("#InspiredBy");
            if (string.IsNullOrEmpty(await inspiredByInput.InputValueAsync()))
                await inspiredByInput.FillAsync("E2E Inspired Scent");

            var productBadgeInput = Page.Locator("#ProductBadge");
            if (string.IsNullOrEmpty(await productBadgeInput.InputValueAsync()))
                await productBadgeInput.FillAsync("New E2E");

            var categorySelect = Page.Locator("select[name='CategoryId']");
            var categoryCurrentVal = await categorySelect.InputValueAsync();
            if (string.IsNullOrEmpty(categoryCurrentVal) || categoryCurrentVal == "0")
                await categorySelect.SelectOptionAsync(new[] { "3" }); // Unisex

            var seoTitleInput = Page.Locator("#SeoTitle");
            if (string.IsNullOrEmpty(await seoTitleInput.InputValueAsync()))
                await seoTitleInput.FillAsync("E2E Updated Seo Title");

            var seoDescTextarea = Page.Locator("#SeoDescription");
            if (string.IsNullOrEmpty(await seoDescTextarea.InputValueAsync()))
                await seoDescTextarea.FillAsync("E2E Updated Seo Description for the edited product.");

            var imageUrlInput = Page.Locator("input[name='ImageUrl']");
            if (string.IsNullOrEmpty(await imageUrlInput.InputValueAsync()))
                await imageUrlInput.FillAsync("/images/products/azure-oud-1.jpg");

            // Edit form uses "Update Product" button (distinct from Create's "Save Product")
            await Page.Locator("button:has-text('Update Product')").ClickAsync();

            // Verify update alert and DB price updates
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();
            decimal dbPrice = await Db.GetProductPriceByNameAsync(updatedProductName);
            Assert.That(dbPrice, Is.EqualTo(1799.00m), "Updated product price did not match expected value in database");

            // 3. Status Toggle
            var updatedRow = Page.Locator($"tr:has-text('{updatedProductName}')");
            var featuredToggle = updatedRow.Locator("input.status-toggle[data-type='featured']");
            
            // Toggle IsFeatured
            await featuredToggle.CheckAsync();
            await Page.WaitForTimeoutAsync(1000); // Allow AJAX call to process

            bool isFeaturedDb = await Db.GetProductIsFeaturedByNameAsync(updatedProductName);
            Assert.That(isFeaturedDb, Is.True, "Status toggle did not persist featured flag inside database");

            // 4. Delete Product (Soft delete check)
            await updatedRow.Locator("button[title='Delete']").ClickAsync();
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();

            // Verify product is soft-deleted (IsDeleted = 1) in database
            using var conn = new SqlConnection(ConnectionString);
            using var cmd = new SqlCommand("SELECT IsDeleted FROM Products WHERE ProductName = @Name", conn);
            cmd.Parameters.AddWithValue("@Name", updatedProductName);
            await conn.OpenAsync();
            var isDeleted = await cmd.ExecuteScalarAsync();
            Assert.That(isDeleted, Is.Not.Null);
            Assert.That(Convert.ToBoolean(isDeleted), Is.True, "Product delete action did not mark product as soft-deleted in database");
        }

        // =========================================================================
        // ADMIN CUSTOMER DIRECTORY AND REGISTRATION VALIDATION
        // =========================================================================

        [Test]
        public async Task TestAdmin_CustomerDirectoryRegistration()
        {
            // 1. Register a new user
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string testEmail = $"dir_test_{timestamp}@example.com";
            string testPassword = "Password123!";
            _cleanupEmails.Add(testEmail);

            await Page.GotoAsync($"{BaseUrl}/Account/Register");
            await Page.Locator("#FirstName").FillAsync("Directory");
            await Page.Locator("#LastName").FillAsync("User");
            await Page.Locator("#Email").FillAsync(testEmail);
            // Unique 10-digit phone to avoid DB unique constraint violations
            string uniquePhone2 = (DateTime.Now.Ticks % 9000000000L + 1000000000L).ToString();
            await Page.Locator("#Phone").FillAsync(uniquePhone2);
            await Page.Locator("#Password").FillAsync(testPassword);
            await Page.Locator("#ConfirmPassword").FillAsync(testPassword);
            await Page.Locator("button:has-text('Create Account')").ClickAsync();

            // 2. Verify registered user shows in admin directory index list
            // Login admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            // Navigate to Admin Customer Directory
            var adminDashboard = new AdminDashboardPage(Page, BaseUrl);
            await adminDashboard.ClickCustomersSidebarAsync();

            // Check that the registered email is displayed
            await Assertions.Expect(Page.Locator($"tr:has-text('{testEmail}')")).ToBeVisibleAsync();

            // Retrieve latest registered email from DB
            string latestEmailDb = await Db.GetLatestCustomerEmailAsync();
            Assert.That(latestEmailDb, Is.EqualTo(testEmail), "Registered customer email does not match latest registered user in database");
        }

        // =========================================================================
        // ADMIN SUPPORT MESSAGES AND ACTIONS
        // =========================================================================

        [Test]
        public async Task TestAdmin_SupportInquiries()
        {
            // Insert mock inquiry direct into SQL
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string inqEmail = $"inquiry_{timestamp}@example.com";
            _cleanupInquiryEmails.Add(inqEmail);

            using (var conn = new SqlConnection(ConnectionString))
            {
                using var cmd = new SqlCommand(@"
                    INSERT INTO ContactInquiries (Name, Email, Phone, Subject, Message, IsReplied, CreatedDate) 
                    VALUES (@Name, @Email, @Phone, @Subject, @Message, 0, GETDATE())", conn);
                cmd.Parameters.AddWithValue("@Name", "E2E Sender");
                cmd.Parameters.AddWithValue("@Email", inqEmail);
                cmd.Parameters.AddWithValue("@Phone", "1234567890");
                cmd.Parameters.AddWithValue("@Subject", "E2E Message Subject");
                cmd.Parameters.AddWithValue("@Message", "Testing support message inbox dashboard workflow.");
                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();
            }

            // Login admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            // Go to Admin Support Tab
            await Page.GotoAsync($"{BaseUrl}/Admin/Support");
            
            // Switch to Inquiries Tab
            await Page.Locator("#inquiries-tab").ClickAsync();

            // Verify inquiry is listed in the UI
            var inqRow = Page.Locator($"tr:has-text('{inqEmail}')");
            await Assertions.Expect(inqRow).ToBeVisibleAsync();

            // Mark Inquiry as Replied
            await inqRow.Locator("button[title='Mark Replied']").ClickAsync();
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();

            // Verify DB is updated to IsReplied = 1
            using (var conn = new SqlConnection(ConnectionString))
            {
                using var cmd = new SqlCommand("SELECT IsReplied FROM ContactInquiries WHERE Email = @Email", conn);
                cmd.Parameters.AddWithValue("@Email", inqEmail);
                await conn.OpenAsync();
                var isReplied = await cmd.ExecuteScalarAsync();
                Assert.That(isReplied, Is.Not.Null);
                Assert.That(Convert.ToBoolean(isReplied), Is.True, "Mark Replied action did not update the inquiry status in the database");
            }
        }

        // =========================================================================
        // ADMIN DASHBOARD COUNTS VALIDATION AGAINST DATABASE
        // =========================================================================

        [Test]
        public async Task TestAdmin_DashboardCountsAgainstDatabase()
        {
            // Login admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            // Dashboard is active
            await Assertions.Expect(Page.Locator("h1:has-text('Dashboard Overview')")).ToBeVisibleAsync();

            // Extract UI counts
            var orderCountUiText = await Page.Locator("div.card:has(h6:has-text('Total Orders')) h3").TextContentAsync();
            var productCountUiText = await Page.Locator("div.card:has(h6:has-text('Total Products')) h3").TextContentAsync();
            var customerCountUiText = await Page.Locator("div.card:has(h6:has-text('Customers')) h3").TextContentAsync();

            int orderCountUi = int.Parse(orderCountUiText ?? "0");
            int productCountUi = int.Parse(productCountUiText ?? "0");
            int customerCountUi = int.Parse(customerCountUiText ?? "0");

            // Retrieve SQL DB counts
            int orderCountDb = await Db.GetOrderCountAsync();
            int productCountDb = await Db.GetProductCountAsync();
            int customerCountDb = await Db.GetCustomerCountAsync();

            // Assertions
            Assert.That(orderCountUi, Is.EqualTo(orderCountDb), "Total orders count on admin dashboard does not match database");
            Assert.That(productCountUi, Is.EqualTo(productCountDb), "Total products count on admin dashboard does not match database");
            Assert.That(customerCountUi, Is.EqualTo(customerCountDb), "Total customers count on admin dashboard does not match database");
        }

        // =========================================================================
        // RESPONSIVE/MOBILE VIEWPORT SMOKE TESTS
        // =========================================================================

        [Test]
        public async Task TestViewport_ResponsiveSmoke()
        {
            // Set browser context size to mobile viewport (iPhone X dimensions: 375x812)
            await Page.SetViewportSizeAsync(375, 812);

            // 1. Mobile Home Page Load
            await Page.GotoAsync(BaseUrl);
            await Assertions.Expect(Page.Locator("span.brand-text")).ToHaveTextAsync("SEYARA");

            // Verify mobile burger menu is visible
            var burgerMenu = Page.Locator("button.navbar-toggler");
            await Assertions.Expect(burgerMenu).ToBeVisibleAsync();

            // 2. Mobile Catalog page load
            await Page.GotoAsync($"{BaseUrl}/Product");
            await Assertions.Expect(Page.Locator("h1:has-text('Fragrances Catalog')")).ToBeVisibleAsync();

            // Verify mobile filter trigger drawer button is visible
            var mobileFilterTrigger = Page.Locator("button[data-bs-target='#filterDrawer']");
            await Assertions.Expect(mobileFilterTrigger).ToBeVisibleAsync();

            // Click mobile filter button, ensure drawer slides out
            await mobileFilterTrigger.ClickAsync();
            await Assertions.Expect(Page.Locator("#filterDrawer")).ToBeVisibleAsync();
        }

        // =========================================================================
        // BROKEN LINK AND BROKEN IMAGE VALIDATION
        // =========================================================================

        [Test]
        public async Task TestCatalog_ImageAndNavigationLinksValidation()
        {
            await Page.GotoAsync(BaseUrl);

            using var httpClient = new HttpClient();

            // 1. Broken image validation on HomePage
            var images = await Page.Locator("img").AllAsync();
            Assert.That(images.Count, Is.GreaterThan(0));

            foreach (var img in images)
            {
                string? src = await img.GetAttributeAsync("src");
                if (string.IsNullOrEmpty(src)) continue;

                // Build absolute URL for validation
                string fullUrl = src.StartsWith("http", StringComparison.OrdinalIgnoreCase) 
                    ? src 
                    : $"{BaseUrl}{src}";

                // Skip base64 or blob images
                if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) continue;

                var response = await httpClient.GetAsync(fullUrl);
                Assert.That((int)response.StatusCode, Is.LessThan(400), $"Image broken at: {fullUrl} (returned {response.StatusCode})");
            }

            // 2. Navigation menu links validation (Layout internal links return 200 OK)
            var links = await Page.Locator("header a[href], footer a[href]").AllAsync();
            var checkedUrls = new HashSet<string>();

            foreach (var link in links)
            {
                string? href = await link.GetAttributeAsync("href");
                if (string.IsNullOrEmpty(href)) continue;
                
                // Validate internal links
                if (href.StartsWith("/") && !href.StartsWith("//") && href != "#" && !href.StartsWith("javascript:"))
                {
                    string fullUrl = $"{BaseUrl}{href}";
                    if (checkedUrls.Contains(fullUrl)) continue;
                    checkedUrls.Add(fullUrl);

                    var response = await httpClient.GetAsync(fullUrl);
                    Assert.That((int)response.StatusCode, Is.LessThan(400), $"Internal link broken at: {fullUrl} (returned {response.StatusCode})");
                }
            }
        }

        // =========================================================================
        // ADMIN SITE SETTINGS — TAB NAVIGATION AND FORM SAVE
        // =========================================================================

        [Test]
        public async Task TestAdmin_SiteSettingsTabsAndSave()
        {
            // Login admin
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            // Navigate to Settings
            var settingsPage = new AdminSettingsPage(Page, BaseUrl);
            await settingsPage.NavigateAsync();

            // 1. Verify the Branding tab is active by default
            await Assertions.Expect(Page.Locator("#tab-branding")).ToHaveClassAsync(new Regex(".*active.*"));
            await Assertions.Expect(Page.Locator("#panel-branding")).ToBeVisibleAsync();

            // 2. Navigate through all tabs and verify each panel becomes visible
            await settingsPage.ClickContactTabAsync();
            await Assertions.Expect(Page.Locator("#panel-contact")).ToBeVisibleAsync();

            await settingsPage.ClickPaymentTabAsync();
            await Assertions.Expect(Page.Locator("#panel-payment")).ToBeVisibleAsync();

            await settingsPage.ClickSmtpTabAsync();
            await Assertions.Expect(Page.Locator("#panel-smtp")).ToBeVisibleAsync();

            await settingsPage.ClickShippingTabAsync();
            await Assertions.Expect(Page.Locator("#panel-shipping")).ToBeVisibleAsync();

            await settingsPage.ClickContentTabAsync();
            await Assertions.Expect(Page.Locator("#panel-content")).ToBeVisibleAsync();

            // 3. Navigate to Branding tab and update BrandName field
            await settingsPage.ClickBrandingTabAsync();
            await Assertions.Expect(Page.Locator("#panel-branding")).ToBeVisibleAsync();

            // Read current BrandName value so we can restore it
            string originalBrandName = await settingsPage.GetBrandNameValueAsync();
            string testBrandName = "SeyaraTestBrand";
            await settingsPage.FillBrandNameAsync(testBrandName);

            // 4. Navigate to Shipping tab and adjust shipping charge
            await settingsPage.ClickShippingTabAsync();
            string originalShipping = await settingsPage.GetShippingChargeValueAsync();
            await settingsPage.FillShippingChargeAsync("99");

            try
            {
                // 5. Submit the form
                await settingsPage.ClickSaveAllSettingsAsync();

                // 6. Verify success alert appears
                await Assertions.Expect(settingsPage.SuccessAlert).ToBeVisibleAsync();

                // 7. Reload settings page and confirm the BrandName was persisted
                await settingsPage.NavigateAsync();
                await settingsPage.ClickBrandingTabAsync();
                string persistedBrandName = await settingsPage.GetBrandNameValueAsync();
                Assert.That(persistedBrandName, Is.EqualTo(testBrandName), "BrandName was not persisted after saving settings");
            }
            finally
            {
                // 8. Restore original values
                await settingsPage.NavigateAsync();
                await settingsPage.ClickBrandingTabAsync();
                await settingsPage.FillBrandNameAsync(originalBrandName);
                await settingsPage.ClickShippingTabAsync();
                if (!string.IsNullOrEmpty(originalShipping))
                    await settingsPage.FillShippingChargeAsync(originalShipping);
                await settingsPage.ClickSaveAllSettingsAsync();
                await Assertions.Expect(settingsPage.SuccessAlert).ToBeVisibleAsync();
            }
        }

        // =========================================================================
        // CONTACT US FORM SUBMISSION AND ADMIN SUPPORT DASHBOARD VERIFICATION
        // =========================================================================

        [Test]
        public async Task TestContactUs_SubmitInquiryAndVerifyInAdmin()
        {
            // 1. Navigate to the Contact Us page as an anonymous user
            var contactPage = new ContactUsPage(Page, BaseUrl);
            await contactPage.NavigateAsync();
            await Assertions.Expect(contactPage.PageHeading).ToBeVisibleAsync();

            // 2. Fill and submit the contact form
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string inqEmail = $"contact_test_{timestamp}@example.com";
            _cleanupInquiryEmails.Add(inqEmail);

            await contactPage.FillNameAsync("Contact Tester");
            await contactPage.FillEmailAsync(inqEmail);
            await contactPage.FillPhoneAsync("9876500000");
            await contactPage.FillSubjectAsync("E2E Contact Form Test Subject");
            await contactPage.FillMessageAsync("This is an automated E2E test inquiry message submitted via Playwright.");
            await contactPage.SubmitInquiryAsync();

            // 3. Verify the success confirmation is shown on the page
            await Assertions.Expect(contactPage.SuccessAlert).ToBeVisibleAsync();

            // 4. Verify the inquiry was persisted in the database
            bool existsInDb;
            using (var conn = new SqlConnection(ConnectionString))
            {
                using var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM ContactInquiries WHERE Email = @Email",
                    conn);
                cmd.Parameters.AddWithValue("@Email", inqEmail);
                await conn.OpenAsync();
                var result = await cmd.ExecuteScalarAsync();
                existsInDb = result != null && Convert.ToInt32(result) > 0;
            }
            Assert.That(existsInDb, Is.True, "Contact inquiry was not saved to the database after form submission");

            // 5. Login as admin and verify inquiry appears in the Support dashboard
            var adminLogin = new AdminLoginPage(Page, BaseUrl);
            await adminLogin.NavigateAsync();
            await adminLogin.LoginAsync("admin@seyara.com", "AdminPass123");

            await Page.GotoAsync($"{BaseUrl}/Admin/Support");
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

            // Switch to Inquiries tab if needed
            var inquiriesTab = Page.Locator("#inquiries-tab");
            if (await inquiriesTab.IsVisibleAsync())
                await inquiriesTab.ClickAsync();

            // Verify the inquiry row is visible with the correct email
            var inqRow = Page.Locator($"tr:has-text('{inqEmail}')");
            await Assertions.Expect(inqRow).ToBeVisibleAsync();

            // 6. Mark it as replied and verify the DB is updated
            await inqRow.Locator("button[title='Mark Replied']").ClickAsync();
            await Assertions.Expect(Page.Locator(".alert-success")).ToBeVisibleAsync();

            using (var conn = new SqlConnection(ConnectionString))
            {
                using var cmd = new SqlCommand(
                    "SELECT IsReplied FROM ContactInquiries WHERE Email = @Email",
                    conn);
                cmd.Parameters.AddWithValue("@Email", inqEmail);
                await conn.OpenAsync();
                var isReplied = await cmd.ExecuteScalarAsync();
                Assert.That(isReplied, Is.Not.Null);
                Assert.That(Convert.ToBoolean(isReplied), Is.True,
                    "Mark Replied action did not update IsReplied to true in the database");
            }
        }
    }
}
