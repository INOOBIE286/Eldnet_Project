using System.ComponentModel.DataAnnotations;
using LeaveDesk.Models;
using Xunit;

namespace LeaveDesk.Tests;

public sealed class RequestRulesTests
{
    [Theory]
    [InlineData(4, 4, 1)]
    [InlineData(5, 6, 0)]
    [InlineData(4, 7, 2)]
    [InlineData(7, 13, 5)]
    [InlineData(7, 6, 0)]
    public void WorkdaysCountInclusiveWeekdays(int first, int last, int expected)
    {
        Assert.Equal(expected, LeaveRules.Workdays(new DateOnly(2026, 12, first), new DateOnly(2026, 12, last)));
    }

    [Theory]
    [InlineData(4, 7, 1, true)]
    [InlineData(5, 6, 1, false)]
    [InlineData(7, 4, 1, false)]
    [InlineData(4, 7, null, false)]
    public void LeaveRequiresTypeAndUsableDateRange(int start, int end, int? type, bool valid)
    {
        var form = new RequestForm
        {
            Kind = RequestKind.Leave, StartDate = new DateOnly(2026, 12, start),
            EndDate = new DateOnly(2026, 12, end), LeaveTypeId = type, Reason = "Test case"
        };
        Assert.Equal(valid, IsValid(form));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(720, true)]
    [InlineData(0, false)]
    [InlineData(721, false)]
    [InlineData(null, false)]
    public void OvertimeRequiresSupportedDuration(int? minutes, bool valid)
    {
        var form = new RequestForm
        {
            Kind = RequestKind.Overtime, StartDate = new DateOnly(2026, 12, 7),
            Minutes = minutes, Reason = "Test case"
        };
        Assert.Equal(valid, IsValid(form));
    }

    [Fact]
    public void UndertimeRequiresDepartureTime()
    {
        var form = new RequestForm
        {
            Kind = RequestKind.Undertime, StartDate = new DateOnly(2026, 12, 7), Reason = "Test case"
        };
        Assert.False(IsValid(form));
        form.RequestedTime = new TimeOnly(15, 0);
        Assert.True(IsValid(form));
    }

    [Fact]
    public void LeaveDateRangeCannotExceed366CalendarDays()
    {
        var form = new RequestForm
        {
            Kind = RequestKind.Leave, StartDate = new DateOnly(2026, 1, 5), LeaveTypeId = 1,
            EndDate = new DateOnly(2027, 1, 6), Reason = "Test case"
        };
        Assert.False(IsValid(form));
    }

    private static bool IsValid(RequestForm form) =>
        Validator.TryValidateObject(form, new ValidationContext(form), [], validateAllProperties: true);
}
