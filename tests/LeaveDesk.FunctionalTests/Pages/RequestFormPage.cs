using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Pages;

/// <summary>New request form with its Leave, Overtime, and Undertime tabs.</summary>
public sealed class RequestFormPage(IPage page) : PageObject(page)
{
    private const string Outcome = ".detail-header, .validation-summary-errors, .field-validation-error";

    private ILocator Form => Page.Locator("form[action*='Save']");
    private ILocator SubmitButton => Page.GetByRole(AriaRole.Button, new() { Name = "Submit request" });

    public async Task OpenAsync(string kind) => await Page.GotoAsync($"/Requests/Create?kind={kind}");

    public async Task SubmitLeaveAsync(string leaveType, DateOnly start, DateOnly end, string reason)
    {
        await OpenAsync("Leave");
        await Page.GetByLabel("Leave type").SelectOptionAsync(new SelectOptionValue { Label = leaveType });
        await Page.GetByLabel("Start date").FillAsync(TestDates.Iso(start));
        await Page.GetByLabel("End date").FillAsync(TestDates.Iso(end));
        await Page.GetByLabel("Reason").FillAsync(reason);
        await SubmitAsync(SubmitButton, Outcome);
    }

    /// <summary>Opens the owner's edit form for a pending leave request and saves new dates and reason.</summary>
    public async Task EditLeaveAsync(int id, DateOnly start, DateOnly end, string reason)
    {
        await Page.GotoAsync($"/Requests/Edit?kind=Leave&id={id}");
        await Page.GetByLabel("Start date").FillAsync(TestDates.Iso(start));
        await Page.GetByLabel("End date").FillAsync(TestDates.Iso(end));
        await Page.GetByLabel("Reason").FillAsync(reason);
        await SubmitAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }), Outcome);
    }

    public async Task SubmitOvertimeAsync(DateOnly date, int minutes, string reason)
    {
        await OpenAsync("Overtime");
        await Page.GetByLabel("Date", new() { Exact = true }).FillAsync(TestDates.Iso(date));
        await Page.GetByLabel("Duration in minutes").FillAsync(minutes.ToString());
        await Page.GetByLabel("Reason").FillAsync(reason);
        await DisableBrowserValidationAsync(Form);
        await SubmitAsync(SubmitButton, Outcome);
    }

    /// <summary>Submits undertime. Pass null to leave the departure time empty.</summary>
    public async Task SubmitUndertimeAsync(DateOnly date, string? departureTime, string reason)
    {
        await OpenAsync("Undertime");
        await Page.GetByLabel("Date", new() { Exact = true }).FillAsync(TestDates.Iso(date));
        if (departureTime is not null)
            await Page.GetByLabel("Requested departure time").FillAsync(departureTime);
        await Page.GetByLabel("Reason").FillAsync(reason);
        await DisableBrowserValidationAsync(Form);
        await SubmitAsync(SubmitButton, Outcome);
    }
}
