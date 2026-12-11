using LeaveDesk.FunctionalTests.Pages;
using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Tests;

/// <summary>F-02 Leave Request Submission: FR-06 to FR-10.</summary>
[TestFixture, Category("F-02 Leave Request Submission")]
public sealed class F02_LeaveRequestSubmissionTests : LeaveDeskTest
{
    [Test, Property("Requirement", "FR-06")]
    [Description("TC-06: Submit vacation leave from Monday to Wednesday.")]
    public async Task TC06_ValidLeave_IsSavedAsPendingWithSubmittedDetails()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);
        var start = TestDates.Monday(0);
        var end = TestDates.Day(0, DayOfWeek.Wednesday);
        var reason = Tag("TC-06") + " family trip";

        await form.SubmitLeaveAsync("Vacation leave", start, end, reason);

        await Expect(details.Notice).ToHaveTextAsync("Request submitted.");
        await Expect(details.Title).ToHaveTextAsync("Vacation leave");
        await Expect(details.Status).ToHaveTextAsync("Pending");
        await Expect(details.Schedule).ToHaveTextAsync("Jan 4 – Jan 6, 2027");
        await Expect(details.Duration).ToHaveTextAsync("3 days");
        await Expect(details.Reason).ToHaveTextAsync(reason);
    }

    [Test, Property("Requirement", "FR-07")]
    [Description("TC-07: Submit leave from Friday to the following Monday.")]
    public async Task TC07_LeaveAcrossAWeekend_CountsWeekdaysOnly()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);

        await form.SubmitLeaveAsync("Vacation leave", TestDates.Day(1, DayOfWeek.Friday), TestDates.Monday(2), Tag("TC-07"));

        await Expect(details.Status).ToHaveTextAsync("Pending");
        await Expect(details.Schedule).ToHaveTextAsync("Jan 15 – Jan 18, 2027");
        await Expect(details.Duration).ToHaveTextAsync("2 days");
    }

    [Test, Property("Requirement", "FR-08")]
    [Description("TC-08: Submit leave covering only a Saturday and Sunday.")]
    public async Task TC08_WeekendOnlyLeave_IsRejectedAndNotSaved()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var list = new RequestListPage(page);
        var before = await list.CountMyRequestsAsync();

        await form.SubmitLeaveAsync("Vacation leave", TestDates.Day(3, DayOfWeek.Saturday),
            TestDates.Day(3, DayOfWeek.Sunday), Tag("TC-08"));

        await Expect(form.FieldError("EndDate")).ToHaveTextAsync("Select a range with at least one weekday.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before), "No leave request should be created.");
    }

    [Test, Property("Requirement", "FR-09")]
    [Description("TC-09: Submit leave whose end date is before its start date.")]
    public async Task TC09_EndDateBeforeStartDate_IsRejectedAndNotSaved()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var list = new RequestListPage(page);
        var before = await list.CountMyRequestsAsync();

        await form.SubmitLeaveAsync("Vacation leave", TestDates.Day(4, DayOfWeek.Friday), TestDates.Monday(4), Tag("TC-09"));

        await Expect(form.FieldError("EndDate")).ToHaveTextAsync("Enter a date range of up to 366 calendar days.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before), "No leave request should be created.");
    }

    [Test, Property("Requirement", "FR-10")]
    [Description("TC-10: Submit leave that overlaps a pending leave request.")]
    public async Task TC10_OverlappingLeave_IsRejectedAndNotSaved()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);
        var list = new RequestListPage(page);
        await form.SubmitLeaveAsync("Vacation leave", TestDates.Monday(5), TestDates.Day(5, DayOfWeek.Tuesday), Tag("TC-10 first"));
        await Expect(details.Status).ToHaveTextAsync("Pending");
        var before = await list.CountMyRequestsAsync();

        await form.SubmitLeaveAsync("Sick leave", TestDates.Day(5, DayOfWeek.Tuesday),
            TestDates.Day(5, DayOfWeek.Wednesday), Tag("TC-10 overlap"));

        await Expect(form.FormErrors).ToContainTextAsync("Those dates overlap an existing pending or approved leave request.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before), "The overlapping request should not be created.");
    }
}
