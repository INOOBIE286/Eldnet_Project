using LeaveDesk.Data;
using LeaveDesk.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MySqlConnector;

namespace LeaveDesk.Controllers;

[Authorize(Roles = Roles.Manager)]
public sealed class DirectoryController(DirectoryStore store, IPasswordHasher<Employee> passwords) : Controller
{
    public async Task<IActionResult> Index(CancellationToken token) =>
        View(new DirectoryPage(await store.Employees(token), await store.Departments(token), await store.LeaveTypes(token)));

    [HttpGet]
    public async Task<IActionResult> Employee(int? id, CancellationToken token)
    {
        if (id is null) return await EmployeeView(new EmployeeForm { HiredOn = DateOnly.FromDateTime(DateTime.Today) }, token);
        var employee = await store.FindEmployee(id.Value, token);
        if (employee is null || employee.Role != Roles.Employee) return NotFound();
        return await EmployeeView(new EmployeeForm
        {
            Id = employee.Id, Name = employee.Name, Email = employee.Email, Position = employee.Position,
            DepartmentId = employee.DepartmentId, HiredOn = employee.HiredOn
        }, token);
    }

    [HttpPost]
    public async Task<IActionResult> Employee(EmployeeForm input, CancellationToken token)
    {
        if (input.Id < 0) return BadRequest();
        if (input.Id == 0 && string.IsNullOrWhiteSpace(input.Password))
            ModelState.AddModelError(nameof(input.Password), "Set an initial password.");
        if (!ModelState.IsValid) return await EmployeeView(input, token);
        var profile = new Employee(input.Id, input.Name, input.Email, input.Position, input.DepartmentId!.Value,
            "", input.HiredOn!.Value, Roles.Employee, true, 1);
        var hash = string.IsNullOrEmpty(input.Password) ? null : passwords.HashPassword(profile, input.Password);
        try
        {
            if (!await store.SaveEmployee(input, hash, token)) return NotFound();
            return Saved("Employee saved.");
        }
        catch (MySqlException ex) when (ex.Number is 1062 or 1216 or 1452)
        {
            ModelState.AddModelError("", ex.Number == 1062 ? "That email is already in use." : "Select an existing department.");
            return await EmployeeView(input, token);
        }
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(int id, bool active, CancellationToken token)
    {
        if (!await store.SetEmployeeActive(id, active, token)) return NotFound();
        return Saved(active ? "Employee reactivated." : "Employee archived.");
    }

    [HttpGet]
    public async Task<IActionResult> Department(int? id, CancellationToken token)
    {
        if (id is null) return View(new DepartmentForm());
        var department = (await store.Departments(token)).SingleOrDefault(d => d.Id == id);
        return department is null ? NotFound() : View(new DepartmentForm { Id = department.Id, Name = department.Name });
    }

    [HttpPost]
    public async Task<IActionResult> Department(DepartmentForm input, CancellationToken token)
    {
        if (input.Id < 0) return BadRequest();
        if (!ModelState.IsValid) return View(input);
        try
        {
            if (!await store.SaveDepartment(input, token)) return NotFound();
            return Saved("Department saved.");
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            ModelState.AddModelError(nameof(input.Name), "That department already exists.");
            return View(input);
        }
    }

    [HttpGet]
    public async Task<IActionResult> LeaveType(int? id, CancellationToken token)
    {
        if (id is null) return View(new LeaveTypeForm());
        var type = (await store.LeaveTypes(token)).SingleOrDefault(t => t.Id == id);
        return type is null ? NotFound() : View(new LeaveTypeForm
        {
            Id = type.Id, Name = type.Name, DefaultDays = type.DefaultDays
        });
    }

    [HttpPost]
    public async Task<IActionResult> LeaveType(LeaveTypeForm input, CancellationToken token)
    {
        if (input.Id < 0) return BadRequest();
        if (!ModelState.IsValid) return View(input);
        try
        {
            if (!await store.SaveLeaveType(input, token)) return NotFound();
            return Saved("Leave type saved.");
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            ModelState.AddModelError(nameof(input.Name), "That leave type already exists.");
            return View(input);
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteItem(string category, int id, CancellationToken token)
    {
        if (category is not ("department" or "leave-type")) return BadRequest();
        try
        {
            if (!await store.DeleteCatalogItem(category == "leave-type", id, token)) return NotFound();
            return Saved("Record deleted.");
        }
        // MySQL can hide constraint details when the app user has limited grants.
        catch (MySqlException ex) when (ex.Number is 1217 or 1451)
        {
            TempData["Alert"] = "This record is used by an employee or request and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }
    }

    private IActionResult Saved(string message)
    {
        TempData["Notice"] = message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> EmployeeView(EmployeeForm input, CancellationToken token)
    {
        ViewBag.Departments = new SelectList(await store.Departments(token), "Id", "Name");
        if (input.Id > 0)
            ViewBag.EmployeeActive = (await store.FindEmployee(input.Id, token))?.Active;
        return View("Employee", input);
    }
}
