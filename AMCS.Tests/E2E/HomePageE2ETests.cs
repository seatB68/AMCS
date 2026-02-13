using Microsoft.Playwright;
using NUnit.Framework;

namespace AMCS.Tests.E2E;

/// <summary>
/// E2E tests for the AMCS UI. Requires the Next.js app running at BASE_URL (default http://localhost:3000).
/// Run: cd AMCS.UI &amp;&amp; npm run dev -- --webpack
/// </summary>
[TestFixture]
[Explicit("Requires AMCS.UI running. Run: cd AMCS.UI && npm run dev --webpack")]
public sealed class HomePageE2ETests
{
    private const string BaseUrl = "http://localhost:3000";
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;

    [SetUp]
    public async Task SetUp()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    [TearDown]
    public void TearDown()
    {
        _browser?.CloseAsync();
        _playwright?.Dispose();
    }

    [Test]
    public async Task DisplaysJobMarketplaceHeading()
    {
        var page = await _browser.NewPageAsync();
        await page.GotoAsync(BaseUrl);
        var heading = page.GetByRole(AriaRole.Heading, new() { NameRegex = new System.Text.RegularExpressions.Regex("Job Marketplace", System.Text.RegularExpressions.RegexOptions.IgnoreCase) });
        await heading.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
    }

    [Test]
    public async Task DisplaysNavigationTabs()
    {
        var page = await _browser.NewPageAsync();
        await page.GotoAsync(BaseUrl);
        await page.GetByRole(AriaRole.Link, new() { NameRegex = new System.Text.RegularExpressions.Regex("AMCS Marketplace") })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        var mainTabs = page.Locator(".tabs").First;
        await mainTabs.GetByRole(AriaRole.Button, new() { Name = "Search" }).WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        await mainTabs.GetByRole(AriaRole.Button, new() { Name = "Post Job" }).WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
    }
}
