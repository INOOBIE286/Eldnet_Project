using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using LeaveDesk.Data;
using LeaveDesk.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("signin", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddSingleton(_ => new MySqlDataSourceBuilder(
    builder.Configuration.GetConnectionString("LeaveDesk")
    ?? throw new InvalidOperationException("Set ConnectionStrings:LeaveDesk before signing in.")).Build());
builder.Services.AddScoped<DirectoryStore>();
builder.Services.AddScoped<RequestStore>();
builder.Services.AddSingleton<IPasswordHasher<Employee>, PasswordHasher<Employee>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.Name = "LeaveDesk.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.Events.OnValidatePrincipal = async context =>
    {
        var identity = context.Principal!;
        var id = identity.FindFirstValue(ClaimTypes.NameIdentifier);
        var version = identity.FindFirstValue("auth_version");
        var directory = context.HttpContext.RequestServices.GetRequiredService<DirectoryStore>();
        if (!int.TryParse(id, CultureInfo.InvariantCulture, out var employeeId)
            || !int.TryParse(version, CultureInfo.InvariantCulture, out var authVersion)
            || !await directory.IsSessionValid(employeeId, authVersion, context.HttpContext.RequestAborted))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    };
});

var app = builder.Build();
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
