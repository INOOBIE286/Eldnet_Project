namespace LeaveDesk.FunctionalTests.Pages;

/// <summary>Details of one request, as seen by its owner or by a reviewing manager.</summary>
public sealed class RequestDetailsPage(IPage page) : PageObject(page)
{
    public ILocator Status => Page.Locator(".detail-header .pill");
    public ILocator Title => Page.Locator(".detail-header h2");
    public ILocator Schedule => Detail("Schedule");
    public ILocator Duration => Detail("Duration");
    public ILocator DepartureTime => Detail("Departure time");
    public ILocator ReviewedBy => Detail("Reviewed by");
    public ILocator Reason => Page.Locator("xpath=//h3[normalize-space()='Reason']/following-sibling::p[1]");
    public ILocator ManagerNote => Page.Locator("xpath=//h3[normalize-space()='Manager note']/following-sibling::p[1]");
    public ILocator ApproveButton => Page.GetByRole(AriaRole.Button, new() { Name = "Approve" });
    public ILocator RejectButton => Page.GetByRole(AriaRole.Button, new() { Name = "Reject" });
    public ILocator EditLink => Page.GetByRole(AriaRole.Link, new() { Name = "Edit request" });
    public ILocator WithdrawButton => Page.GetByRole(AriaRole.Button, new() { Name = "Withdraw request" });

    /// <summary>Withdraws the request, accepting the confirmation prompt, and waits for the result.</summary>
    public async Task WithdrawAsync() => await SubmitAsync(WithdrawButton, ".flash");

    /// <summary>The kind and id of the request currently shown, taken from the page address.</summary>
    public RequestRef Current
    {
        get
        {
            // The default route puts the id in the path (/Requests/Details/42?kind=Leave);
            // links typed by hand put it in the query (?kind=Leave&id=42). Accept both.
            var uri = new Uri(Page.Url);
            var kind = Regex.Match(uri.Query, "kind=([A-Za-z]+)").Groups[1].Value;
            var match = Regex.Match(uri.AbsolutePath, @"/Details/(\d+)$");
            if (!match.Success) match = Regex.Match(uri.Query, @"id=(\d+)");
            var id = int.Parse(match.Groups[1].Value);
            return new RequestRef(kind, id);
        }
    }

    public async Task<IResponse?> OpenAsync(RequestRef request, bool review = false) =>
        await Page.GotoAsync($"/Requests/Details?kind={request.Kind}&id={request.Id}{(review ? "&review=true" : "")}");

    public async Task ApproveAsync(string? note = null) => await DecideAsync(ApproveButton, note);
    public async Task RejectAsync(string? note = null) => await DecideAsync(RejectButton, note);

    private async Task DecideAsync(ILocator button, string? note)
    {
        if (note is not null) await Page.GetByLabel("Manager note").FillAsync(note);
        await SubmitAsync(button, ".flash");
    }

    private ILocator Detail(string term) =>
        Page.Locator($"xpath=//dl[contains(@class,'details')]//dt[normalize-space()='{term}']/following-sibling::dd");
}

public sealed record RequestRef(string Kind, int Id);
