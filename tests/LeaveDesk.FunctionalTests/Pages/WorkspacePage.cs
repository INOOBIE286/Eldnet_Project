namespace LeaveDesk.FunctionalTests.Pages;

/// <summary>Sidebar and Overview of a signed-in user.</summary>
public sealed class WorkspacePage(IPage page) : PageObject(page)
{
    public ILocator Welcome => Page.Locator(".welcome h2");
    public ILocator SignedInName => Page.Locator(".sidebar-footer strong");
    public ILocator SignedInRole => Page.Locator(".sidebar-footer small");
    public ILocator SignOutButton => Page.GetByRole(AriaRole.Button, new() { Name = "Sign out" });

    public async Task GotoOverviewAsync() => await Page.GotoAsync("/");

    public async Task SignOutAsync()
    {
        await SubmitAsync(SignOutButton, "#login-title");
    }

    /// <summary>Reads a balance such as "Vacation leave 8 days" from the Overview page.</summary>
    public async Task<int> BalanceAsync(string leaveType)
    {
        await GotoOverviewAsync();
        var text = await Page.Locator(".balance").Filter(new() { HasText = leaveType }).Locator("strong").InnerTextAsync();
        return int.Parse(Regex.Match(text, @"\d+").Value);
    }
}
