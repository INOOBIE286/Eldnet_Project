namespace LeaveDesk.FunctionalTests.Pages;

/// <summary>Common browser interactions shared by the page objects.</summary>
public abstract class PageObject(IPage page)
{
    protected IPage Page { get; } = page;

    /// <summary>Flash message shown after a successful operation.</summary>
    public ILocator Notice => Page.Locator(".flash.good");

    /// <summary>Flash message shown when an operation is refused.</summary>
    public ILocator Alert => Page.Locator(".flash.bad");

    /// <summary>Form-level errors returned by the server.</summary>
    public ILocator FormErrors => Page.Locator(".validation-summary-errors");

    public ILocator Heading => Page.Locator("main h1").First;

    /// <summary>Server error shown beside one field, for example data-valmsg-for="EndDate".</summary>
    public ILocator FieldError(string field) => Page.Locator($"span.field-validation-error[data-valmsg-for='{field}']");

    /// <summary>Clicks a submit button and waits until the page that answers the POST is shown.</summary>
    protected async Task SubmitAsync(ILocator button, string outcomeSelector)
    {
        await button.ClickAsync();
        await Page.Locator(outcomeSelector).First.WaitForAsync();
    }

    /// <summary>
    /// Turns off the browser's own form checks (required, min, max) so that the
    /// server-side business rule is exercised, as it would be by a modified client.
    /// </summary>
    protected Task DisableBrowserValidationAsync(ILocator form) =>
        form.EvaluateAsync("form => form.noValidate = true");
}
