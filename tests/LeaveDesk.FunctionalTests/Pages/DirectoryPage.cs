using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests.Pages;

/// <summary>Manager's Employee directory: employees, departments, and leave types.</summary>
public sealed class DirectoryPage(IPage page) : PageObject(page)
{
    private const string Outcome = ".flash, .validation-summary-errors, .field-validation-error";

    public ILocator ProfileCount => Page.Locator(".panel-heading").Filter(new() { HasText = "Employees" }).Locator(".muted");
    public ILocator Departments => Page.Locator(".panel").Filter(new() { Has = Page.Locator("h2", new() { HasText = "Departments" }) })
        .Locator(".catalog-row > span");

    public async Task GotoAsync() => await Page.GotoAsync("/Directory");

    public ILocator EmployeeRow(string email) => Page.Locator("tbody tr").Filter(new() { HasText = email });

    public async Task AddEmployeeAsync(TestAccount account, string position, string department, DateOnly hiredOn)
    {
        await Page.GotoAsync("/Directory/Employee");
        await Page.GetByLabel("Full name").FillAsync(account.Name);
        await Page.GetByLabel("Work email").FillAsync(account.Email);
        await Page.GetByLabel("Job title").FillAsync(position);
        await Page.GetByLabel("Department").SelectOptionAsync(new SelectOptionValue { Label = department });
        await Page.GetByLabel("Hire date").FillAsync(TestDates.Iso(hiredOn));
        await Page.GetByLabel("Initial password").FillAsync(account.Password);
        await SubmitAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Save employee" }), Outcome);
    }

    /// <summary>Opens the employee's profile and archives it, accepting the confirmation prompt.</summary>
    public async Task ArchiveEmployeeAsync(string email)
    {
        await GotoAsync();
        await EmployeeRow(email).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await SubmitAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Archive employee" }), Outcome);
    }

    /// <summary>Opens an archived employee's profile and reactivates it.</summary>
    public async Task ReactivateEmployeeAsync(string email)
    {
        await GotoAsync();
        await EmployeeRow(email).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await SubmitAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Reactivate employee" }), Outcome);
    }

    public async Task AddDepartmentAsync(string name)
    {
        await Page.GotoAsync("/Directory/Department");
        await Page.GetByLabel("Department name").FillAsync(name);
        await SubmitAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Save department" }), Outcome);
    }

    /// <summary>Deletes a department from the directory, accepting the confirmation prompt.</summary>
    public async Task DeleteDepartmentAsync(string name)
    {
        await GotoAsync();
        await SubmitAsync(Page.GetByRole(AriaRole.Button, new() { Name = $"Delete {name}", Exact = true }), Outcome);
    }
}
