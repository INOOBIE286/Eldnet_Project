namespace LeaveDesk.FunctionalTests.Support;

/// <summary>
/// Leave dates used by the suite. Each test owns its own week so that the
/// overlapping-leave rule never links two tests together.
/// </summary>
public static class TestDates
{
    /// <summary>Monday, 4 January 2027.</summary>
    private static readonly DateOnly FirstMonday = new(2027, 1, 4);

    public static DateOnly Monday(int week) => FirstMonday.AddDays(7 * week);
    public static DateOnly Day(int week, DayOfWeek day) => Monday(week).AddDays(((int)day + 6) % 7);

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd");
}
