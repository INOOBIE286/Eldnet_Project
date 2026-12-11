using System.Diagnostics;
using System.Text;
using LeaveDesk.FunctionalTests.Support;

namespace LeaveDesk.FunctionalTests;

/// <summary>
/// Runs once before all tests. If Leave Desk is not already running, it starts
/// Start-LocalDemo.ps1 in the background (fresh demo database + web app), waits until the
/// Sign in page answers, and stops it after the last test. If the site is already up, it is used as is.
/// </summary>
[SetUpFixture]
public sealed class LeaveDeskServer
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(4);
    private Process? server;
    private readonly StringBuilder log = new();

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        if (await IsUpAsync()) return;

        var root = FindProjectRoot()
            ?? throw new InvalidOperationException("Could not find Start-LocalDemo.ps1 above " + TestContext.CurrentContext.TestDirectory);
        var port = new Uri(TestSettings.BaseUrl).Port;
        var arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{Path.Combine(root, "Start-LocalDemo.ps1")}\" -WebPort {port}";
        var mySqlBin = TestContext.Parameters.Get("MySqlBin", "");
        if (!string.IsNullOrWhiteSpace(mySqlBin)) arguments += $" -MySqlBin \"{mySqlBin}\"";

        server = new Process
        {
            StartInfo = new ProcessStartInfo("powershell.exe", arguments)
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };
        server.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.AppendLine(e.Data); };
        server.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.AppendLine(e.Data); };
        server.Start();
        server.BeginOutputReadLine();
        server.BeginErrorReadLine();

        var deadline = DateTime.UtcNow + StartupTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (server.HasExited) Fail("Start-LocalDemo.ps1 stopped before Leave Desk started.");
            if (await IsUpAsync()) return;
            await Task.Delay(1000);
        }
        Fail($"Leave Desk did not start within {StartupTimeout.TotalMinutes:0} minutes.");
    }

    [OneTimeTearDown]
    public void Stop()
    {
        if (server is null) return;
        // Stops PowerShell together with the demo MySQL server and the web app it started.
        if (!server.HasExited) server.Kill(entireProcessTree: true);
        server.Dispose();
    }

    private void Fail(string message)
    {
        string output;
        lock (log) output = log.ToString();
        Stop();
        Assert.Fail($"{message}\n\nOutput of Start-LocalDemo.ps1:\n{output}");
    }

    private static async Task<bool> IsUpAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var response = await http.GetAsync(TestSettings.BaseUrl + "/Account/Login");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    private static string? FindProjectRoot()
    {
        for (var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Start-LocalDemo.ps1"))) return dir.FullName;
        return null;
    }
}
