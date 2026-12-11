using System.ComponentModel.DataAnnotations;

namespace LeaveDesk.Models;

public enum RequestKind { Leave, Overtime, Undertime }
public enum RequestStatus { Pending, Approved, Rejected }

public sealed class RequestForm : IValidatableObject
{
    public int Id { get; set; }
    public RequestKind Kind { get; set; }
    [Display(Name = "Date"), Required, DataType(DataType.Date)]
    public DateOnly? StartDate { get; set; }
    [Display(Name = "End date"), DataType(DataType.Date)]
    public DateOnly? EndDate { get; set; }
    [Display(Name = "Leave type")]
    public int? LeaveTypeId { get; set; }
    [Display(Name = "Duration in minutes")]
    public int? Minutes { get; set; }
    [Display(Name = "Requested departure time"), DataType(DataType.Time)]
    public TimeOnly? RequestedTime { get; set; }
    [Required, StringLength(500)]
    public string Reason { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // The selected request kind determines which fields are required.
        if (Kind == RequestKind.Leave)
        {
            if (LeaveTypeId is null or <= 0)
                yield return Error("Select a leave type.", nameof(LeaveTypeId));
            if (EndDate is null)
                yield return Error("Enter an end date.", nameof(EndDate));
            else if (StartDate is DateOnly start && EndDate is DateOnly end)
            {
                if (end < start || end.DayNumber - start.DayNumber >= 366)
                    yield return Error("Enter a date range of up to 366 calendar days.", nameof(EndDate));
                else if (LeaveRules.Workdays(start, end) == 0)
                    yield return Error("Select a range with at least one weekday.", nameof(EndDate));
            }
        }
        if (Kind == RequestKind.Overtime && Minutes is null or < 1 or > 720)
            yield return Error("Enter between 1 and 720 minutes.", nameof(Minutes));
        if (Kind == RequestKind.Undertime && RequestedTime is null)
            yield return Error("Enter a departure time.", nameof(RequestedTime));
    }

    private static ValidationResult Error(string message, string member) => new(message, [member]);
}

public static class LeaveRules
{
    public static int Workdays(DateOnly start, DateOnly end)
    {
        if (end < start) return 0;
        var total = end.DayNumber - start.DayNumber + 1;
        var result = total / 7 * 5;
        for (var offset = 0; offset < total % 7; offset++)
        {
            var day = start.AddDays(offset).DayOfWeek;
            if (day is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) result++;
        }
        return result;
    }
}

public sealed record WorkRequest(int Id, RequestKind Kind, int EmployeeId, string Employee, DateOnly StartDate,
    DateOnly? EndDate, int? LeaveTypeId, string? LeaveType, int? Days, int? Minutes, TimeOnly? RequestedTime,
    string Reason, RequestStatus Status, string? Reviewer, string? ReviewNote, DateTime CreatedAt,
    DateTime? ReviewedAt)
{
    public string Schedule => Kind switch
    {
        RequestKind.Leave when EndDate != StartDate => $"{StartDate:MMM d} – {EndDate:MMM d, yyyy}",
        _ => StartDate.ToString("MMM d, yyyy")
    };

    public string Amount => Kind switch
    {
        RequestKind.Leave => $"{Days} {(Days == 1 ? "day" : "days")}",
        RequestKind.Overtime => $"{Minutes} min",
        _ => RequestedTime?.ToString("h:mm tt") ?? "—"
    };

    public RequestForm ToForm() => new()
    {
        Id = Id, Kind = Kind, StartDate = StartDate, EndDate = EndDate, LeaveTypeId = LeaveTypeId,
        Minutes = Minutes, RequestedTime = RequestedTime, Reason = Reason
    };
}

public sealed record RequestPage(bool Review, RequestStatus? Status, IReadOnlyList<WorkRequest> Requests);
public sealed record Dashboard(IReadOnlyList<WorkRequest> Recent, IReadOnlyList<LeaveBalance> Balances,
    int Pending, int Approved, int Rejected, int ToReview);
