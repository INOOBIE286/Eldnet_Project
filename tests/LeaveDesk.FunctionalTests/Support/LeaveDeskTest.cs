using LeaveDesk.FunctionalTests.Pages;

namespace LeaveDesk.FunctionalTests.Support;

/// <summary>
/// Base class for every Leave Desk test. Microsoft.Playwright.NUnit's BrowserTest supplies the
/// browser; this class opens isolated browser contexts signed in as a given role.
/// </summary>
public abstract class LeaveDeskTest : BrowserTest
{
    private readonly List<IPage> pages = [];

    [OneTimeSetUp]
    public void RequireSettings()
    {
        if (string.IsNullOrEmpty(TestSettings.DemoPassword))
            Assert.Fail("Set DemoPassword in leavedesk.runsettings or LEAVEDESK_DEMO_PASSWORD.");
    }

    /// <summary>Opens a new tab in its own browser context, signed in as the given role.</summary>
    protected async Task<IPage> OpenAsAsync(Role role)
    {
        var state = role == Role.Anonymous ? null : await AuthSession.StatePathAsync(Browser, role);
        var context = await NewContext(new() { BaseURL = TestSettings.BaseUrl, StorageStatePath = state });
        context.SetDefaultTimeout(15000);
        var page = await context.NewPageAsync();
        // Archive and delete buttons ask for confirmation with window.confirm. Accept it as a user would.
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        pages.Add(page);
        return page;
    }

    /// <summary>Unique text that identifies the records one test creates.</summary>
    protected static string Tag(string testId) => $"{testId} run {TestSettings.RunId}";

    /// <summary>Attaches a screenshot of each open tab when a test fails.</summary>
    [TearDown]
    public async Task CaptureFailureAsync()
    {
        var open = pages.ToList();
        pages.Clear();
        if (TestContext.CurrentContext.Result.Outcome.Status != NUnit.Framework.Interfaces.TestStatus.Failed) return;
        var folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "failures");
        Directory.CreateDirectory(folder);
        for (var i = 0; i < open.Count; i++)
        {
            if (open[i].IsClosed) continue;
            var path = Path.Combine(folder, $"{TestContext.CurrentContext.Test.Name}-{i + 1}.png");
            await open[i].ScreenshotAsync(new() { Path = path, FullPage = true });
            TestContext.AddTestAttachment(path);
        }
    }
}
