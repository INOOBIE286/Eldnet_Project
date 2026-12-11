namespace LeaveDesk.FunctionalTests.Support;

/// <summary>Reads run settings, with environment variables taking priority.</summary>
public static class TestSettings
{
    public static string BaseUrl =>
        (Environment.GetEnvironmentVariable("LEAVEDESK_TEST_URL")
         ?? TestContext.Parameters.Get("BaseUrl", "http://localhost:5180")).TrimEnd('/');

    public static string DemoPassword =>
        Environment.GetEnvironmentVariable("LEAVEDESK_DEMO_PASSWORD")
        ?? TestContext.Parameters.Get("DemoPassword", "");

    /// <summary>Short value that keeps records created by this run unique.</summary>
    public static string RunId { get; } = DateTime.Now.ToString("MMddHHmmss");
}
