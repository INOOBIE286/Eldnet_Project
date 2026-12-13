using LeaveDesk.FunctionalTests.Pages;
using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Tests;

/// <summary>F-03 Overtime and Undertime Requests: FR-11 to FR-15.</summary>
[TestFixture, Category("F-03 Overtime and Undertime Requests")]
public sealed class F03_OvertimeUndertimeRequestTests : LeaveDeskTest
{
    private static readonly DateOnly WorkDay = TestDates.Day(12, DayOfWeek.Thursday);

    [Test, Property("Requirement", "FR-11")]
    [Description("TC-11: Submit overtime at the 720-minute upper limit.")]
    public async Task TC11_OvertimeAtUpperLimit_IsSavedAsPending()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);
        var reason = Tag("TC-11") + " month-end closing";

        await form.SubmitOvertimeAsync(WorkDay, 720, reason);

        await Expect(details.Notice).ToHaveTextAsync("Request submitted.");
        await Expect(details.Title).ToHaveTextAsync("Overtime");
        await Expect(details.Status).ToHaveTextAsync("Pending");
        await Expect(details.Duration).ToHaveTextAsync("720 min");
        await Expect(details.Schedule).ToHaveTextAsync("Apr 1, 2027");
        await Expect(details.Reason).ToHaveTextAsync(reason);
    }

    [Test, Property("Requirement", "FR-12")]
    [Description("TC-12: Submit overtime of 721 minutes, one above the limit.")]
    public async Task TC12_OvertimeAboveUpperLimit_IsRejectedAndNotSaved()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var list = new RequestListPage(page);
        var before = await list.CountMyRequestsAsync();

        await form.SubmitOvertimeAsync(WorkDay, 721, Tag("TC-12"));

        await Expect(form.FieldError("Minutes")).ToHaveTextAsync("Enter between 1 and 720 minutes.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before), "No overtime request should be created.");
    }

    [Test, Property("Requirement", "FR-13")]
    [Description("TC-13: Submit overtime of 0 minutes, one below the limit.")]
    public async Task TC13_OvertimeBelowLowerLimit_IsRejectedAndNotSaved()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var list = new RequestListPage(page);
        var before = await list.CountMyRequestsAsync();

        await form.SubmitOvertimeAsync(WorkDay, 0, Tag("TC-13"));

        await Expect(form.FieldError("Minutes")).ToHaveTextAsync("Enter between 1 and 720 minutes.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before), "No overtime request should be created.");
    }

    [Test, Property("Requirement", "FR-14")]
    [Description("TC-14: Submit undertime with a 15:30 departure time.")]
    public async Task TC14_Undertime_IsSavedWithTheRequestedDepartureTime()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var details = new RequestDetailsPage(page);
        var reason = Tag("TC-14") + " medical appointment";

        await form.SubmitUndertimeAsync(WorkDay, "15:30", reason);

        await Expect(details.Title).ToHaveTextAsync("Undertime");
        await Expect(details.Status).ToHaveTextAsync("Pending");
        await Expect(details.DepartureTime).ToHaveTextAsync("3:30 PM");
        await Expect(details.Reason).ToHaveTextAsync(reason);

        // The stored value, not just the display, must be 15:30: the edit form shows it again.
        await page.GotoAsync($"/Requests/Edit?kind=Undertime&id={details.Current.Id}");
        await Expect(page.GetByLabel("Requested departure time")).ToHaveValueAsync("15:30");
    }

    [Test, Property("Requirement", "FR-15")]
    [Description("TC-15: Submit undertime without a departure time.")]
    public async Task TC15_UndertimeWithoutDepartureTime_IsRejectedAndNotSaved()
    {
        var page = await OpenAsAsync(Role.QaEmployee);
        var form = new RequestFormPage(page);
        var list = new RequestListPage(page);
        var before = await list.CountMyRequestsAsync();

        await form.SubmitUndertimeAsync(WorkDay, null, Tag("TC-15"));

        await Expect(form.FieldError("RequestedTime")).ToHaveTextAsync("Enter a departure time.");
        Assert.That(await list.CountMyRequestsAsync(), Is.EqualTo(before), "No undertime request should be created.");
    }
}
