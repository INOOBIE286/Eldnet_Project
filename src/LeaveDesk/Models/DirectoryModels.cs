using System.ComponentModel.DataAnnotations;

namespace LeaveDesk.Models;

public static class Roles
{
    public const string Employee = "Employee";
    public const string Manager = "Manager";
}

public sealed class LoginViewModel
{
    [Display(Name = "Work email"), Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
    [Required, StringLength(256), DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed record Employee(int Id, string Name, string Email, string Position, int DepartmentId,
    string Department, DateOnly HiredOn, string Role, bool Active, int AuthVersion);
public sealed record EmployeeLogin(Employee Employee, string PasswordHash);
public sealed record Department(int Id, string Name);
public sealed record LeaveType(int Id, string Name, int DefaultDays);
public sealed record LeaveBalance(string Name, int Days);

public sealed class EmployeeForm
{
    public int Id { get; set; }
    [Display(Name = "Full name"), Required, StringLength(100)]
    public string Name { get; set; } = "";
    [Display(Name = "Work email"), Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
    [Display(Name = "Job title"), Required, StringLength(100)]
    public string Position { get; set; } = "";
    [Display(Name = "Department"), Required, Range(1, int.MaxValue)]
    public int? DepartmentId { get; set; }
    [Display(Name = "Hire date"), Required, DataType(DataType.Date)]
    public DateOnly? HiredOn { get; set; }
    [DataType(DataType.Password), StringLength(256, MinimumLength = 8)]
    public string? Password { get; set; }
}

public sealed class DepartmentForm
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
}

public sealed class LeaveTypeForm
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    [Display(Name = "Default days"), Range(0, 365)]
    public int DefaultDays { get; set; }
}

public sealed record DirectoryPage(IReadOnlyList<Employee> Employees, IReadOnlyList<Department> Departments,
    IReadOnlyList<LeaveType> LeaveTypes);
