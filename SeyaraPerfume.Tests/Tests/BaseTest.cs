using Microsoft.Playwright;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using SeyaraPerfume.Tests.Helpers;
using System;
using System.IO;
using System.Threading.Tasks;

namespace SeyaraPerfume.Tests.Tests
{
    public class BaseTest
    {
        protected IPlaywright Playwright { get; private set; }
        protected IBrowser Browser { get; private set; }
        protected IBrowserContext Context { get; private set; }
        protected IPage Page { get; private set; }
        protected DatabaseHelper Db { get; private set; }

        protected string BaseUrl => "http://localhost:5067";
        protected string ConnectionString => "Server=(localdb)\\MSSQLLocalDB;Database=SeyaraPerfumeDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        [SetUp]
        public async Task Setup()
        {
            Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
            
            // Runs headless by default. Can set to false to debug locally
            Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });

            Context = await Browser.NewContextAsync(new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = 1280, Height = 800 }
            });

            Page = await Context.NewPageAsync();
            Db = new DatabaseHelper(ConnectionString);
        }

        [TearDown]
        public async Task Teardown()
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            {
                try
                {
                    // Resolve physical directory location under test project folder root
                    string projectDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
                    string screenshotDir = Path.Combine(projectDir, "Screenshots");
                    
                    if (!Directory.Exists(screenshotDir))
                    {
                        Directory.CreateDirectory(screenshotDir);
                    }

                    string testName = TestContext.CurrentContext.Test.Name;
                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string screenshotPath = Path.Combine(screenshotDir, $"{testName}_{timestamp}.png");

                    await Page.ScreenshotAsync(new PageScreenshotOptions
                    {
                        Path = screenshotPath,
                        FullPage = true
                    });
                    
                    TestContext.AddTestAttachment(screenshotPath, $"Failure Screenshot for {testName}");
                    Console.WriteLine($"[FAILURE] Test failed. Screenshot captured and saved to: {screenshotPath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to capture failure screenshot: {ex.Message}");
                }
            }

            if (Page != null) await Page.CloseAsync();
            if (Context != null) await Context.CloseAsync();
            if (Browser != null) await Browser.CloseAsync();
            Playwright?.Dispose();
        }
    }
}
