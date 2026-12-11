namespace LeaveDesk.FunctionalTests.Pages;

/// <summary>My requests and the manager's Approval queue share this table.</summary>
public sealed class RequestListPage(IPage page) : PageObject(page)
{
    public ILocator Rows => Page.Locator("#request-results tbody tr");

    public async Task<IResponse?> GotoMyRequestsAsync() => await Page.GotoAsync("/Requests");

    public async Task<IResponse?> GotoApprovalQueueAsync(string? status = null) =>
        await Page.GotoAsync("/Requests/Review" + (status is null ? "" : $"?status={status}"));

    public async Task<int> CountMyRequestsAsync()
    {
        await GotoMyRequestsAsync();
        return await Rows.CountAsync();
    }

    /// <summary>Queue row for a request, found through its accessible "Review Leave request 7" link.</summary>
    public ILocator QueueRow(RequestRef request) => Rows.Filter(new()
    {
        Has = Page.GetByRole(AriaRole.Link, new() { NameRegex = new Regex($" {request.Kind} request {request.Id}$") })
    });
}
