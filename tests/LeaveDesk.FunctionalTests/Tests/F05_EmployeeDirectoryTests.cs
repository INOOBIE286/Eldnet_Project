using LeaveDesk.FunctionalTests.Pages;
using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Tests;

/// <summary>F-05 Employee Directory Management: FR-21 to FR-25.</summary>
[TestFixture, Category("F-05 Employee Directory Management")]
public sealed class F05_EmployeeDirectoryTests : LeaveDeskTest
{
    private static readonly DateOnly HireDate = new(2026, 12, 1);

    [Test, Property("Requirement", "FR-21")]
    [Description("TC-21: Manager adds a new employee, who then signs in.")]
    public async Task TC21_NewEmployee_IsListedAndReceivesDefaultBalances()
    {
        var manager = await OpenAsAsync(Role.Manager);
        var directory = new DirectoryPage(manager);
        var hire = TestAccounts.NewEmployee("Nina", "tc21");

        await directory.AddEmployeeAsync(hire, "Junior Developer", "Engineering", HireDate);

        await Expect(directory.Notice).ToHaveTextAsync("Employee saved.");
        var row = directory.EmployeeRow(hire.Email);
        await Expect(row).ToContainTextAsync(hire.Name);
        await Expect(row).ToContainTextAsync($"Junior Developer · {hire.Email}");
        await Expect(row.Locator("td").Nth(1)).ToHaveTextAsync("Engineering");
        await Expect(row.Locator(".pill")).ToHaveTextAsync("Active");

        var newcomer = await OpenAsAsync(Role.Anonymous);
        await new LoginPage(newcomer).SignInAsync(hire);
        var workspace = new WorkspacePage(newcomer);
        await Expect(workspace.Welcome).ToHaveTextAsync("Welcome, Nina.");
        Assert.That(await workspace.BalanceAsync("Vacation leave"), Is.EqualTo(10));
        Assert.That(await workspace.BalanceAsync("Sick leave"), Is.EqualTo(8));
    }

    [Test, Property("Requirement", "FR-22")]
    [Description("TC-22: Manager adds an employee using an email that is already registered.")]
    public async Task TC22_DuplicateEmail_IsRejectedAndNoProfileIsAdded()
    {
        var manager = await OpenAsAsync(Role.Manager);
        var directory = new DirectoryPage(manager);
        await directory.GotoAsync();
        var before = await directory.ProfileCount.InnerTextAsync();
        var duplicate = TestAccounts.NewEmployee("Duplicate", "tc22") with { Email = TestAccounts.Ana.Email };

        await directory.AddEmployeeAsync(duplicate, "Operations Associate", "Operations", HireDate);

        await Expect(directory.FormErrors).ToContainTextAsync("That email is already in use.");
        await directory.GotoAsync();
        await Expect(directory.ProfileCount).ToHaveTextAsync(before);
        await Expect(directory.EmployeeRow(TestAccounts.Ana.Email)).ToHaveCountAsync(1);
    }

    [Test, Property("Requirement", "FR-23")]
    [Description("TC-23: Manager archives a signed-in employee, then reactivates the profile.")]
    public async Task TC23_ArchivedEmployee_LosesTheirSessionAndCanBeReactivated()
    {
        var manager = await OpenAsAsync(Role.Manager);
        var directory = new DirectoryPage(manager);
        var leaver = TestAccounts.NewEmployee("Leo", "tc23");
        await directory.AddEmployeeAsync(leaver, "Support Analyst", "Engineering", HireDate);
        await Expect(directory.Notice).ToHaveTextAsync("Employee saved.");
        var leaverPage = await OpenAsAsync(Role.Anonymous);
        await new LoginPage(leaverPage).SignInAsync(leaver);
        await Expect(new WorkspacePage(leaverPage).Welcome).ToHaveTextAsync("Welcome, Leo.");

        await directory.ArchiveEmployeeAsync(leaver.Email);

        await Expect(directory.Notice).ToHaveTextAsync("Employee archived.");
        await Expect(directory.EmployeeRow(leaver.Email).Locator(".pill")).ToHaveTextAsync("Archived");
        await leaverPage.GotoAsync("/Requests");
        await Expect(leaverPage).ToHaveURLAsync(new Regex("/Account/Login"));

        await directory.ReactivateEmployeeAsync(leaver.Email);

        await Expect(directory.Notice).ToHaveTextAsync("Employee reactivated.");
        await Expect(directory.EmployeeRow(leaver.Email)).ToHaveCountAsync(1);
        await Expect(directory.EmployeeRow(leaver.Email).Locator(".pill")).ToHaveTextAsync("Active");
    }

    [Test, Property("Requirement", "FR-24")]
    [Description("TC-24: Manager adds a department whose name already exists.")]
    public async Task TC24_DuplicateDepartment_IsRejected()
    {
        var manager = await OpenAsAsync(Role.Manager);
        var directory = new DirectoryPage(manager);
        await directory.GotoAsync();
        var before = await directory.Departments.AllInnerTextsAsync();

        await directory.AddDepartmentAsync("Operations");

        await Expect(directory.FieldError("Name")).ToHaveTextAsync("That department already exists.");
        await directory.GotoAsync();
        Assert.That(await directory.Departments.AllInnerTextsAsync(), Is.EqualTo(before));
    }

    [Test, Property("Requirement", "FR-25")]
    [Description("TC-25: Manager deletes a department that employees belong to.")]
    public async Task TC25_DepartmentInUse_CannotBeDeleted()
    {
        var manager = await OpenAsAsync(Role.Manager);
        var directory = new DirectoryPage(manager);

        await directory.DeleteDepartmentAsync("Operations");

        await Expect(directory.Alert).ToHaveTextAsync("This record is used by an employee or request and cannot be deleted.");
        await Expect(directory.Departments.Filter(new() { HasText = "Operations" })).ToHaveCountAsync(1);
        await Expect(directory.EmployeeRow(TestAccounts.Ana.Email).Locator("td").Nth(1)).ToHaveTextAsync("Operations");
    }
}
