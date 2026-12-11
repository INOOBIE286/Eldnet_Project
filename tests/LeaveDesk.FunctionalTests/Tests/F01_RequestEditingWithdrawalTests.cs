using LeaveDesk.FunctionalTests.Pages;
using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Tests;

/// <summary>F-01 Request Editing and Withdrawal: FR-01 to FR-05.</summary>
[TestFixture, Category("F-01 Request Editing and Withdrawal")]
public sealed class F01_RequestEditingWithdrawalTests : LeaveDeskTest
{
    private static readonly DateOnly OvertimeDay = TestDates.Day(12, DayOfWeek.Friday);

    [Test, Property("Requirement", "FR-01")]
    [Description("TC-01: The owner edits the dates and reason of a pending leave request.")]
    public async Task TC01_PendingLeave_CanBeEditedAndDaysAreRecounted()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);
        await form.SubmitLeaveAsync("Vacation leave", TestDates.Monday(11), TestDates.Day(11, DayOfWeek.Tuesday), Tag("TC-01"));
        await Expect(details.Duration).ToHaveTextAsync("2 days");
        var request = details.Current;
        var reason = Tag("TC-01") + " extended by one day";

        await form.EditLeaveAsync(request.Id, TestDates.Monday(11), TestDates.Day(11, DayOfWeek.Wednesday), reason);

        await Expect(details.Notice).ToHaveTextAsync("Request updated.");
        Assert.That(details.Current, Is.EqualTo(request), "Editing must update the same request, not create a new one.");
        await Expect(details.Status).ToHaveTextAsync("Pending");
        await Expect(details.Schedule).ToHaveTextAsync("Mar 22 – Mar 24, 2027");
        await Expect(details.Duration).ToHaveTextAsync("3 days");
        await Expect(details.Reason).ToHaveTextAsync(reason);
    }

    [Test, Property("Requirement", "FR-02")]
    [Description("TC-02: The owner withdraws a pending leave request, then files the same dates again.")]
    public async Task TC02_PendingLeave_CanBeWithdrawnAndItsDatesAreFreed()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);
        var list = new RequestListPage(page);
        var start = TestDates.Monday(13);
        var end = TestDates.Day(13, DayOfWeek.Tuesday);
        await form.SubmitLeaveAsync("Vacation leave", start, end, Tag("TC-02"));
        var request = details.Current;
        var before = await list.CountMyRequestsAsync();

        await details.OpenAsync(request);
        await details.WithdrawAsync();

        await Expect(list.Notice).ToHaveTextAsync("Request withdrawn.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before - 1));
        var response = await details.OpenAsync(request);
        Assert.That(response?.Status, Is.EqualTo(404), "The withdrawn request should no longer exist.");

        // The overlap rule no longer counts the withdrawn request.
        await form.SubmitLeaveAsync("Vacation leave", start, end, Tag("TC-02 refiled"));
        await Expect(details.Status).ToHaveTextAsync("Pending");
    }

    [Test, Property("Requirement", "FR-03")]
    [Description("TC-03: The owner tries to edit an overtime request after it was approved.")]
    public async Task TC03_ApprovedRequest_CannotBeEdited()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var manager = await OpenAsAsync(Role.Manager);
        var mine = new RequestDetailsPage(employee);
        await new RequestFormPage(employee).SubmitOvertimeAsync(OvertimeDay, 60, Tag("TC-03"));
        var request = mine.Current;
        var review = new RequestDetailsPage(manager);
        await review.OpenAsync(request, review: true);
        await review.ApproveAsync();
        await Expect(review.Notice).ToHaveTextAsync("Request approved.");

        await mine.OpenAsync(request);
        await Expect(mine.Status).ToHaveTextAsync("Approved");
        await Expect(mine.EditLink).ToHaveCountAsync(0);
        await Expect(mine.WithdrawButton).ToHaveCountAsync(0);

        await employee.GotoAsync($"/Requests/Edit?kind=Overtime&id={request.Id}");
        await Expect(employee).ToHaveURLAsync(new Regex(@"/Requests/Details(/" + request.Id + @"\?kind=Overtime|\?kind=Overtime&id=" + request.Id + ")$"));
        await Expect(employee.GetByRole(AriaRole.Button, new() { Name = "Save changes" })).ToHaveCountAsync(0);
        await Expect(mine.Duration).ToHaveTextAsync("60 min");
    }

    [Test, Property("Requirement", "FR-04")]
    [Description("TC-04: The owner withdraws a request that a manager approved while the page was open.")]
    public async Task TC04_RequestApprovedWhilePageIsOpen_CannotBeWithdrawn()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var manager = await OpenAsAsync(Role.Manager);
        var mine = new RequestDetailsPage(employee);
        await new RequestFormPage(employee).SubmitUndertimeAsync(OvertimeDay, "16:00", Tag("TC-04"));
        var request = mine.Current;
        await Expect(mine.WithdrawButton).ToBeVisibleAsync();

        var review = new RequestDetailsPage(manager);
        await review.OpenAsync(request, review: true);
        await review.ApproveAsync();
        await Expect(review.Notice).ToHaveTextAsync("Request approved.");

        await mine.WithdrawAsync();

        await Expect(mine.Alert).ToHaveTextAsync("Pending requests can be withdrawn only by their owner.");
        await mine.OpenAsync(request);
        await Expect(mine.Status).ToHaveTextAsync("Approved");
    }

    [Test, Property("Requirement", "FR-05")]
    [Description("TC-05: An employee opens and edits another employee's request.")]
    public async Task TC05_OtherEmployeesRequest_CannotBeViewedOrEdited()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);

        // Seeded leave #2 is Ana Cruz's pending request.
        var view = await employee.GotoAsync("/Requests/Details?kind=Leave&id=2");
        Assert.That(view?.Status, Is.EqualTo(404));
        await Expect(new RequestDetailsPage(employee).Heading).ToHaveTextAsync("Page not found");

        var edit = await employee.GotoAsync("/Requests/Edit?kind=Leave&id=2");
        Assert.That(edit?.Status, Is.EqualTo(404));
        await Expect(employee.GetByLabel("Reason")).ToHaveCountAsync(0);
    }
}
