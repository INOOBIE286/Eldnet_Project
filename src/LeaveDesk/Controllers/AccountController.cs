using System.Globalization;
using System.Security.Claims;
using LeaveDesk.Data;
using LeaveDesk.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LeaveDesk.Controllers;

public sealed class AccountController : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl) => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Home")
        : View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous, HttpPost, EnableRateLimiting("signin")]
    public async Task<IActionResult> Login(LoginViewModel input, [FromServices] DirectoryStore directory,
        [FromServices] IPasswordHasher<Employee> passwords, CancellationToken token)
    {
        if (!ModelState.IsValid) return View(input);

        var login = await directory.FindLogin(input.Email, token);
        if (login is null || passwords.VerifyHashedPassword(login.Employee, login.PasswordHash, input.Password)
            == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "The email or password is incorrect.");
            return View(input);
        }

        var employee = login.Employee;
        var claims = new Claim[]
        {
            new(ClaimTypes.NameIdentifier, employee.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, employee.Name),
            new(ClaimTypes.Role, employee.Role),
            new("auth_version", employee.AuthVersion.ToString(CultureInfo.InvariantCulture))
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Home/Status.cshtml", 403);
    }
}
