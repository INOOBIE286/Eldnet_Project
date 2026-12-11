using LeaveDesk.FunctionalTests.Pages;

namespace LeaveDesk.FunctionalTests.Support;

/// <summary>
/// Signs in the manager and a fresh QA employee once per run and keeps their cookies,
/// so individual tests do not spend the app's sign-in rate limit.
/// </summary>
public static class AuthSession
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "leavedesk-tests-" + TestSettings.RunId);
    private static TestAccount? qaEmployee;

    /// <summary>Employee created for this run. Starts with the default 10 vacation and 8 sick days.</summary>
    public static TestAccount QaEmployee => qaEmployee ?? throw new InvalidOperationException("Session not prepared.");

    public static async Task<string> StatePathAsync(IBrowser browser, Role role)
    {
        await Gate.WaitAsync();
        try
        {
            var manager = Path.Combine(Folder, "manager.json");
            var employee = Path.Combine(Folder, "qa-employee.json");
            if (!File.Exists(manager))
            {
                Directory.CreateDirectory(Folder);
                await SignInAndSaveAsync(browser, TestAccounts.Manager, manager);
            }
            if (role == Role.QaEmployee && !File.Exists(employee))
            {
                var account = TestAccounts.NewEmployee("Quinn", "qa.employee");
                var context = await NewContextAsync(browser, manager);
                try
                {
                    var directory = new DirectoryPage(await context.NewPageAsync());
                    await directory.AddEmployeeAsync(account, "QA Analyst", "Operations", new DateOnly(2026, 12, 1));
                    await Assertions.Expect(directory.Notice).ToHaveTextAsync("Employee saved.");
                }
                finally
                {
                    await context.CloseAsync();
                }
                await SignInAndSaveAsync(browser, account, employee);
                qaEmployee = account;
            }
            return role == Role.Manager ? manager : employee;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static async Task SignInAndSaveAsync(IBrowser browser, TestAccount account, string path)
    {
        var context = await NewContextAsync(browser, null);
        try
        {
            var page = await context.NewPageAsync();
            await new LoginPage(page).SignInAsync(account);
            await Assertions.Expect(page.Locator("main.main h1")).ToHaveTextAsync("Overview");
            await context.StorageStateAsync(new() { Path = path });
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    private static Task<IBrowserContext> NewContextAsync(IBrowser browser, string? statePath) =>
        browser.NewContextAsync(new() { BaseURL = TestSettings.BaseUrl, StorageStatePath = statePath });
}
