using System.Globalization;
using System.Security.Claims;
using LeaveDesk.Data;
using LeaveDesk.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MySqlConnector;

namespace LeaveDesk.Controllers;

public sealed class RequestsController(RequestStore store, DirectoryStore directory) : Controller
{
    private int Actor => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    [HttpGet]
    public Task<IActionResult> Index(RequestStatus? status, bool partial, CancellationToken token) =>
        Queue(false, status, partial, token);

    [HttpGet, Authorize(Roles = Roles.Manager)]
    public Task<IActionResult> Review(RequestStatus? status, bool partial, CancellationToken token) =>
        Queue(true, status, partial, token);

    private async Task<IActionResult> Queue(bool review, RequestStatus? status, bool partial, CancellationToken token)
    {
        if (!ModelState.IsValid || (status.HasValue && !Enum.IsDefined(status.Value))) return BadRequest();
        var page = new RequestPage(review, status, await store.List(Actor, review, status, token));
        return partial ? PartialView("_RequestTable", page) : View("Index", page);
    }

    [HttpGet]
    public async Task<IActionResult> Details(RequestKind kind, int id, bool review, CancellationToken token)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind)) return BadRequest();
        if (review && !User.IsInRole(Roles.Manager)) return Forbid();
        var request = await store.Find(kind, id, Actor, review, token);
        if (request is null) return NotFound();
        ViewBag.Review = review;
        return View(request);
    }

    [HttpGet]
    public async Task<IActionResult> Create(RequestKind kind = RequestKind.Leave, CancellationToken token = default)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind)) return BadRequest();
        return await Form(new RequestForm { Kind = kind, StartDate = DateOnly.FromDateTime(DateTime.Today) }, token);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(RequestKind kind, int id, CancellationToken token)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind)) return BadRequest();
        var request = await store.Find(kind, id, Actor, false, token);
        if (request is null) return NotFound();
        if (request.Status != RequestStatus.Pending) return RedirectToAction(nameof(Details), new { kind, id });
        return await Form(request.ToForm(), token);
    }

    [HttpPost]
    public async Task<IActionResult> Save(RequestForm input, CancellationToken token)
    {
        if (input.Id < 0 || !Enum.IsDefined(input.Kind) || ModelState["Kind"]?.Errors.Count > 0) return BadRequest();
        if (!ModelState.IsValid) return await Form(input, token);

        try
        {
            var outcome = await store.Save(Actor, input, token);
            if (outcome.Error is null)
            {
                TempData["Notice"] = input.Id == 0 ? "Request submitted." : "Request updated.";
                return RedirectToAction(nameof(Details), new { kind = input.Kind, id = outcome.Id });
            }
            ModelState.AddModelError("", outcome.Error);
        }
        catch (MySqlException ex) when (ex.Number is 1216 or 1452)
        {
            ModelState.AddModelError("", "The selected leave type is unavailable.");
        }
        return await Form(input, token);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(RequestKind kind, int id, CancellationToken token)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind)) return BadRequest();
        if (await store.Delete(kind, id, Actor, token))
            TempData["Notice"] = "Request withdrawn.";
        else
            TempData["Alert"] = "Pending requests can be withdrawn only by their owner.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Decide(RequestKind kind, int id, string? decision, string? note, CancellationToken token)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind) || id <= 0) return BadRequest();
        if (decision is not ("approve" or "reject") || note?.Length > 300)
        {
            TempData["Alert"] = "Choose a decision and keep the note within 300 characters.";
            return RedirectToAction(nameof(Details), new { kind, id, review = true });
        }
        if (await store.Decide(kind, id, Actor, decision == "approve", note, token))
            TempData["Notice"] = decision == "approve" ? "Request approved." : "Request rejected.";
        else
            TempData["Alert"] = "The request could not be processed. Check its status, owner, and available leave balance.";
        return RedirectToAction(nameof(Review));
    }

    private async Task<IActionResult> Form(RequestForm input, CancellationToken token)
    {
        if (input.Kind == RequestKind.Leave)
        {
            ViewBag.LeaveTypes = new SelectList(await directory.LeaveTypes(token), "Id", "Name");
            ViewBag.Balances = await directory.Balances(Actor, token);
        }
        return View("Form", input);
    }
}
