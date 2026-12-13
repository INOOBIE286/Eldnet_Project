using LeaveDesk.FunctionalTests.Pages;
using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Tests;

/// <summary>F-04 Request Approval: FR-16 to FR-20.</summary>
[TestFixture, Category("F-04 Request Approval")]
public sealed class F04_RequestApprovalTests : LeaveDeskTest
{
    /// <summary>The QA employee files leave and returns the new request.</summary>
    private static async Task<RequestRef> FileLeaveAsync(IPage employee, string type, DateOnly start, DateOnly end, string reason)
    {
        var details = new RequestDetailsPage(employee);
        await new RequestFormPage(employee).SubmitLeaveAsync(type, start, end, reason);
        await Assertions.Expect(details.Status).ToHaveTextAsync("Pending");
        return details.Current;
    }

    [Test, Property("Requirement", "FR-16")]
    [Description("TC-16: Manager approves a pending leave request with a note.")]
    public async Task TC16_ManagerApproval_RecordsStatusReviewerAndNote()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var manager = await OpenAsAsync(Role.Manager);
        var request = await FileLeaveAsync(employee, "Vacation leave", TestDates.Monday(6), TestDates.Monday(6), Tag("TC-16"));
        var queue = new RequestListPage(manager);
        var review = new RequestDetailsPage(manager);
        const string note = "Coverage confirmed by the team lead.";

        await queue.GotoApprovalQueueAsync("Pending");
        await Expect(queue.QueueRow(request)).ToContainTextAsync(AuthSession.QaEmployee.Name);
        await review.OpenAsync(request, review: true);
        await review.ApproveAsync(note);

        await Expect(review.Notice).ToHaveTextAsync("Request approved.");
        var mine = new RequestDetailsPage(employee);
        await mine.OpenAsync(request);
        await Expect(mine.Status).ToHaveTextAsync("Approved");
        await Expect(mine.ReviewedBy).ToContainTextAsync("Mira Santos");
        await Expect(mine.ManagerNote).ToHaveTextAsync(note);

        // A decided request no longer offers a decision to the manager.
        await review.OpenAsync(request, review: true);
        await Expect(review.Status).ToHaveTextAsync("Approved");
        await Expect(review.ApproveButton).ToHaveCountAsync(0);
    }

    [Test, Property("Requirement", "FR-17")]
    [Description("TC-17: Approving 2 days of vacation leave lowers the balance by 2.")]
    public async Task TC17_ApprovedLeave_DeductsRequestedDaysFromBalance()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var manager = await OpenAsAsync(Role.Manager);
        var workspace = new WorkspacePage(employee);
        var before = await workspace.BalanceAsync("Vacation leave");
        var request = await FileLeaveAsync(employee, "Vacation leave", TestDates.Monday(7),
            TestDates.Day(7, DayOfWeek.Tuesday), Tag("TC-17"));
        Assert.That(await workspace.BalanceAsync("Vacation leave"), Is.EqualTo(before),
            "Submitting alone must not change the balance.");

        var review = new RequestDetailsPage(manager);
        await review.OpenAsync(request, review: true);
        await review.ApproveAsync();
        await Expect(review.Notice).ToHaveTextAsync("Request approved.");

        Assert.That(await workspace.BalanceAsync("Vacation leave"), Is.EqualTo(before - 2));
    }

    [Test, Property("Requirement", "FR-18")]
    [Description("TC-18: Manager tries to approve 10 days of sick leave against an 8-day balance.")]
    public async Task TC18_LeaveAboveRemainingBalance_CannotBeApproved()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var manager = await OpenAsAsync(Role.Manager);
        var workspace = new WorkspacePage(employee);
        var before = await workspace.BalanceAsync("Sick leave");
        var request = await FileLeaveAsync(employee, "Sick leave", TestDates.Monday(8),
            TestDates.Day(9, DayOfWeek.Friday), Tag("TC-18"));
        var mine = new RequestDetailsPage(employee);
        await Expect(mine.Duration).ToHaveTextAsync("10 days");
        Assert.That(before, Is.LessThan(10), "Precondition: the sick balance must be below 10 days.");

        var review = new RequestDetailsPage(manager);
        await review.OpenAsync(request, review: true);
        await review.ApproveAsync();

        await Expect(review.Alert).ToContainTextAsync("Check its status, owner, and available leave balance.");
        await mine.OpenAsync(request);
        await Expect(mine.Status).ToHaveTextAsync("Pending");
        Assert.That(await workspace.BalanceAsync("Sick leave"), Is.EqualTo(before));
    }

    [Test, Property("Requirement", "FR-19")]
    [Description("TC-19: Manager rejects a pending leave request with a note.")]
    public async Task TC19_RejectedLeave_KeepsTheBalanceAndRecordsTheNote()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var manager = await OpenAsAsync(Role.Manager);
        var workspace = new WorkspacePage(employee);
        var before = await workspace.BalanceAsync("Vacation leave");
        var request = await FileLeaveAsync(employee, "Vacation leave", TestDates.Monday(10),
            TestDates.Day(10, DayOfWeek.Tuesday), Tag("TC-19"));
        const string note = "Two team members are already on leave.";

        var review = new RequestDetailsPage(manager);
        await review.OpenAsync(request, review: true);
        await review.RejectAsync(note);

        await Expect(review.Notice).ToHaveTextAsync("Request rejected.");
        var mine = new RequestDetailsPage(employee);
        await mine.OpenAsync(request);
        await Expect(mine.Status).ToHaveTextAsync("Rejected");
        await Expect(mine.ManagerNote).ToHaveTextAsync(note);
        Assert.That(await workspace.BalanceAsync("Vacation leave"), Is.EqualTo(before));
    }

    [Test, Property("Requirement", "FR-20")]
    [Description("TC-20: An employee opens the approval queue and another employee's request.")]
    public async Task TC20_Employee_CannotReviewRequests()
    {
        var employee = await OpenAsAsync(Role.QaEmployee);
        var queue = new RequestListPage(employee);

        var response = await queue.GotoApprovalQueueAsync();
        Assert.That(response?.Status, Is.EqualTo(403));
        await Expect(queue.Heading).ToHaveTextAsync("Access denied");

        // Seeded overtime #2 belongs to Joel Tan. Opening it for review must also be refused.
        response = await employee.GotoAsync("/Requests/Details?kind=Overtime&id=2&review=true");
        Assert.That(response?.Status, Is.EqualTo(403));
        await Expect(employee.GetByRole(AriaRole.Button, new() { Name = "Approve" })).ToHaveCountAsync(0);
    }
}
