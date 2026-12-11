using System.Globalization;
using System.Security.Claims;
using LeaveDesk.Data;
using LeaveDesk.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveDesk.Controllers;

public sealed class HomeController : Controller
{
    public async Task<IActionResult> Index([FromServices] RequestStore requests,
        [FromServices] DirectoryStore directory, CancellationToken token)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);
        return View(await requests.Dashboard(id, User.IsInRole(Roles.Manager), await directory.Balances(id, token), token));
    }

    [AllowAnonymous]
    public IActionResult About() => View();

    [AllowAnonymous, IgnoreAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error() => View("Status", 500);

    [AllowAnonymous, IgnoreAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Status(int code) => View(code);
}
