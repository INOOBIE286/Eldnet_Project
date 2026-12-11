using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Pages;

public sealed class LoginPage(IPage page) : PageObject(page)
{
    private const string Outcome = "main.main h1, .validation-summary-errors, .field-validation-error, .status-page";

    public ILocator Title => Page.Locator("#login-title");
    public ILocator Email => Page.GetByLabel("Work email");
    public ILocator Password => Page.GetByLabel("Password", new() { Exact = true });
    public ILocator SignInButton => Page.GetByRole(AriaRole.Button, new() { Name = "Sign in" });
    private ILocator Form => Page.Locator(".login-form form");

    public async Task GotoAsync() => await Page.GotoAsync("/Account/Login");

    public async Task FillAsync(string email, string password)
    {
        await Email.FillAsync(email);
        await Password.FillAsync(password);
    }

    /// <summary>Signs in and waits for either the workspace or an error.</summary>
    public async Task SignInAsync(string email, string password, bool skipBrowserValidation = false)
    {
        for (var attempt = 1; ; attempt++)
        {
            await GotoAsync();
            await FillAsync(email, password);
            if (skipBrowserValidation) await DisableBrowserValidationAsync(Form);
            await SubmitAsync(SignInButton, Outcome);

            // The app allows 12 sign-in attempts per minute. Wait out the window once if the suite hits it.
            if (attempt == 1 && await Page.Locator(".status-page").IsVisibleAsync()
                && await Page.Locator(".status-code").InnerTextAsync() == "429")
            {
                await Task.Delay(TimeSpan.FromSeconds(61));
                continue;
            }
            return;
        }
    }

    public Task SignInAsync(TestAccount account) => SignInAsync(account.Email, account.Password);

    /// <summary>True when the browser blocks submission because the field is empty.</summary>
    public Task<bool> IsMissingValueAsync(ILocator field) =>
        field.EvaluateAsync<bool>("input => input.validity.valueMissing");
}
