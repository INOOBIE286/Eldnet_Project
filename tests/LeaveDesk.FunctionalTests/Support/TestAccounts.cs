namespace LeaveDesk.FunctionalTests.Support;

public sealed record TestAccount(string Name, string Email, string Password)
{
    public string GivenName => Name.Split(' ')[0];
}

/// <summary>Seeded classroom accounts and accounts created by the suite.</summary>
public static class TestAccounts
{
    public static TestAccount Manager => new("Mira Santos", "manager@leavedesk.test", TestSettings.DemoPassword);
    public static TestAccount Ana => new("Ana Cruz", "employee@leavedesk.test", TestSettings.DemoPassword);

    /// <summary>Creates details for a new employee. The password is generated for this run only.</summary>
    public static TestAccount NewEmployee(string givenName, string tag) => new(
        $"{givenName} QA{TestSettings.RunId}",
        $"{tag}.{TestSettings.RunId}@leavedesk.test",
        "Qa-" + Guid.NewGuid().ToString("N")[..12]);
}

public enum Role { Anonymous, Manager, QaEmployee }
