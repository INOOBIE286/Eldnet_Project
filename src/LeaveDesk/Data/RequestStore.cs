using LeaveDesk.Models;
using MySqlConnector;

namespace LeaveDesk.Data;

public sealed class RequestStore(MySqlDataSource database)
{
    private const string Select = """
        SELECT h.id, h.kind, h.employee_id, e.name, h.start_date, h.end_date, h.leave_type_id,
               t.name, h.requested_days, h.duration_minutes, h.requested_time, h.reason, h.status,
               m.name, h.review_note, h.created_at, h.reviewed_at
        FROM request_history h JOIN employees e ON e.id=h.employee_id
        LEFT JOIN employees m ON m.id=h.reviewed_by
        LEFT JOIN leave_types t ON t.id=h.leave_type_id
        """;

    public async Task<IReadOnlyList<WorkRequest>> List(int actor, bool review, RequestStatus? status,
        CancellationToken token, int limit = int.MaxValue)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        var owner = review ? "h.employee_id <> @actor" : "h.employee_id = @actor";
        var order = review ? "(h.status <> 'Pending'), h.created_at DESC" : "h.created_at DESC";
        await using var query = connection.Sql(Select +
            $" WHERE {owner} AND (@status IS NULL OR h.status=@status) ORDER BY {order}, h.kind, h.id DESC LIMIT @limit",
            ("actor", actor), ("status", status?.ToString()), ("limit", limit));
        return await query.Read(Map, token);
    }

    public async Task<WorkRequest?> Find(RequestKind kind, int id, int actor, bool review, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        var owner = review ? "h.employee_id <> @actor" : "h.employee_id = @actor";
        await using var query = connection.Sql(Select + $" WHERE h.id=@id AND h.kind=@kind AND {owner}",
            ("id", id), ("kind", kind.ToString()), ("actor", actor));
        return (await query.Read(Map, token)).SingleOrDefault();
    }

    public async Task<Dashboard> Dashboard(int actor, bool manager, IReadOnlyList<LeaveBalance> balances,
        CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql("""
            SELECT COUNT(CASE WHEN employee_id=@actor AND status='Pending' THEN 1 END),
                   COUNT(CASE WHEN employee_id=@actor AND status='Approved' THEN 1 END),
                   COUNT(CASE WHEN employee_id=@actor AND status='Rejected' THEN 1 END),
                   COUNT(CASE WHEN @manager AND employee_id<>@actor AND status='Pending' THEN 1 END)
            FROM request_history
            """, ("actor", actor), ("manager", manager));
        var counts = (await query.Read(r => (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3)), token)).Single();
        return new(await List(actor, false, null, token, 5), balances, counts.Item1, counts.Item2, counts.Item3, counts.Item4);
    }

    public async Task<(int Id, string? Error)> Save(int actor, RequestForm form, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);
        var table = Table(form.Kind);
        int? days = null;
        if (form.Kind == RequestKind.Leave)
        {
            // Serialize overlapping leave submissions for the same employee. The pending guard
            // on the update below handles a request that was processed while its edit form was open.
            await using var employee = connection.Sql("SELECT id FROM employees WHERE id=@actor AND active=TRUE FOR UPDATE",
                ("actor", actor));
            employee.Transaction = transaction;
            if (await employee.ExecuteScalarAsync(token) is null)
                return (0, "This account is inactive.");

            await using var overlap = connection.Sql("""
                SELECT 1 FROM leave_requests
                WHERE employee_id=@actor AND id<>@id AND status IN ('Pending','Approved')
                  AND start_date<=@end AND end_date>=@start LIMIT 1
                """, ("actor", actor), ("id", form.Id), ("start", form.StartDate), ("end", form.EndDate));
            overlap.Transaction = transaction;
            if (await overlap.ExecuteScalarAsync(token) is not null)
                return (0, "Those dates overlap an existing pending or approved leave request.");
            days = LeaveRules.Workdays(form.StartDate!.Value, form.EndDate!.Value);
        }

        var (columns, values, changes) = form.Kind switch
        {
            RequestKind.Leave => ("leave_type_id,end_date,requested_days", "@type,@end,@days",
                "leave_type_id=@type,end_date=@end,requested_days=@days"),
            RequestKind.Overtime => ("duration_minutes", "@minutes", "duration_minutes=@minutes"),
            _ => ("requested_time", "@time", "requested_time=@time")
        };
        await using var write = connection.Sql(form.Id == 0
            ? $"INSERT INTO {table} (employee_id,start_date,reason,{columns}) VALUES (@actor,@start,@reason,{values})"
            : $"UPDATE {table} SET start_date=@start,reason=@reason,{changes} WHERE id=@id AND employee_id=@actor AND status='Pending'",
            ("actor", actor), ("id", form.Id), ("start", form.StartDate), ("reason", form.Reason.Trim()),
            ("type", form.LeaveTypeId), ("end", form.EndDate), ("days", days), ("minutes", form.Minutes),
            ("time", form.RequestedTime));
        write.Transaction = transaction;
        if (await write.ExecuteNonQueryAsync(token) == 0)
            return (0, "This request is no longer available to edit.");
        await transaction.CommitAsync(token);
        return (form.Id == 0 ? checked((int)write.LastInsertedId) : form.Id, null);
    }

    public async Task<bool> Delete(RequestKind kind, int id, int actor, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql(
            $"DELETE FROM {Table(kind)} WHERE id=@id AND employee_id=@actor AND status='Pending'",
            ("id", id), ("actor", actor));
        return await query.ExecuteNonQueryAsync(token) == 1;
    }

    public async Task<bool> Decide(RequestKind kind, int id, int actor, bool approve, string? note, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        // A single InnoDB statement records the decision and debits the balance atomically.
        // The status and balance predicates are rechecked when a concurrent update releases the row locks.
        var sql = kind == RequestKind.Leave && approve ? """
            UPDATE leave_requests r JOIN leave_balances b ON b.employee_id=r.employee_id AND b.leave_type_id=r.leave_type_id
            SET r.status=@status, r.reviewed_by=@actor, r.reviewed_at=CURRENT_TIMESTAMP, r.review_note=@note,
                b.remaining_days=b.remaining_days-r.requested_days
            WHERE r.id=@id AND r.status='Pending' AND r.employee_id<>@actor AND b.remaining_days>=r.requested_days
            """ : $"""
            UPDATE {Table(kind)}
            SET status=@status, reviewed_by=@actor, reviewed_at=CURRENT_TIMESTAMP, review_note=@note
            WHERE id=@id AND status='Pending' AND employee_id<>@actor
            """;
        await using var query = connection.Sql(sql, ("id", id), ("actor", actor),
            ("status", approve ? "Approved" : "Rejected"), ("note", string.IsNullOrWhiteSpace(note) ? null : note.Trim()));
        return await query.ExecuteNonQueryAsync(token) > 0;
    }

    private static string Table(RequestKind kind) => kind switch
    {
        RequestKind.Leave => "leave_requests",
        RequestKind.Overtime => "overtime_requests",
        RequestKind.Undertime => "undertime_requests",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static WorkRequest Map(MySqlDataReader r) => new(r.GetInt32(0), Enum.Parse<RequestKind>(r.GetString(1)),
        r.GetInt32(2), r.GetString(3), r.Date(4), r.IsDBNull(5) ? null : r.Date(5), r.Number(6),
        r.Text(7), r.Number(8), r.Number(9), r.IsDBNull(10) ? null : TimeOnly.FromTimeSpan(r.GetTimeSpan(10)),
        r.GetString(11), Enum.Parse<RequestStatus>(r.GetString(12)), r.Text(13), r.Text(14),
        r.GetDateTime(15), r.IsDBNull(16) ? null : r.GetDateTime(16));
}
