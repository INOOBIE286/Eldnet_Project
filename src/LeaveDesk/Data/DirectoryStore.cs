using LeaveDesk.Models;
using MySqlConnector;

namespace LeaveDesk.Data;

public sealed class DirectoryStore(MySqlDataSource database)
{
    private const string EmployeeSelect = """
        SELECT e.id, e.name, e.email, e.position, e.department_id, d.name, e.hired_on,
               e.role, e.active, e.auth_version
        """;
    private const string EmployeeJoin = " FROM employees e JOIN departments d ON d.id = e.department_id ";

    public async Task<EmployeeLogin?> FindLogin(string email, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql(EmployeeSelect + ", e.password_hash" + EmployeeJoin +
            " WHERE e.email = @email AND e.active = TRUE", ("email", email.Trim()));
        var rows = await query.Read(r => new EmployeeLogin(MapEmployee(r), r.GetString(10)), token);
        return rows.SingleOrDefault();
    }

    public async Task<bool> IsSessionValid(int id, int version, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql("""
            SELECT 1 FROM employees WHERE id = @id AND auth_version = @version AND active = TRUE
            """, ("id", id), ("version", version));
        return await query.ExecuteScalarAsync(token) is not null;
    }

    public async Task<IReadOnlyList<Employee>> Employees(CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql(EmployeeSelect + EmployeeJoin + " ORDER BY e.active DESC, e.name");
        return await query.Read(MapEmployee, token);
    }

    public async Task<Employee?> FindEmployee(int id, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql(EmployeeSelect + EmployeeJoin + " WHERE e.id = @id", ("id", id));
        return (await query.Read(MapEmployee, token)).SingleOrDefault();
    }

    public async Task<IReadOnlyList<Department>> Departments(CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql("SELECT id, name FROM departments ORDER BY name");
        return await query.Read(r => new Department(r.GetInt32(0), r.GetString(1)), token);
    }

    public async Task<IReadOnlyList<LeaveType>> LeaveTypes(CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql("SELECT id, name, default_days FROM leave_types ORDER BY name");
        return await query.Read(r => new LeaveType(r.GetInt32(0), r.GetString(1), r.GetInt32(2)), token);
    }

    public async Task<IReadOnlyList<LeaveBalance>> Balances(int id, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql("""
            SELECT t.name, b.remaining_days FROM leave_balances b
            JOIN leave_types t ON t.id = b.leave_type_id WHERE b.employee_id = @id ORDER BY t.name
            """, ("id", id));
        return await query.Read(r => new LeaveBalance(r.GetString(0), r.GetInt32(1)), token);
    }

    public async Task<bool> SaveEmployee(EmployeeForm input, string? hash, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        var args = new (string, object?)[]
        {
            ("id", input.Id), ("name", input.Name.Trim()), ("email", input.Email.Trim()),
            ("position", input.Position.Trim()), ("department", input.DepartmentId),
            ("hired", input.HiredOn), ("hash", hash)
        };
        if (input.Id > 0)
        {
            await using var update = connection.Sql("""
                UPDATE employees SET name=@name, email=@email, position=@position,
                    department_id=@department, hired_on=@hired,
                    password_hash=COALESCE(@hash, password_hash), auth_version=auth_version+1
                WHERE id=@id AND role='Employee'
                """, args);
            return await update.ExecuteNonQueryAsync(token) == 1;
        }

        await using var transaction = await connection.BeginTransactionAsync(token);
        await using var insert = connection.Sql("""
            INSERT INTO employees (name, email, position, department_id, hired_on, password_hash)
            VALUES (@name, @email, @position, @department, @hired, @hash)
            """, args);
        insert.Transaction = transaction;
        await insert.ExecuteNonQueryAsync(token);
        await using var balance = connection.Sql("""
            INSERT INTO leave_balances (employee_id, leave_type_id, remaining_days)
            SELECT @employee, id, default_days FROM leave_types
            """, ("employee", insert.LastInsertedId));
        balance.Transaction = transaction;
        await balance.ExecuteNonQueryAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }

    public async Task<bool> SetEmployeeActive(int id, bool active, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql("""
            UPDATE employees SET active=@active, auth_version=auth_version+1
            WHERE id=@id AND role='Employee'
            """, ("id", id), ("active", active));
        return await query.ExecuteNonQueryAsync(token) == 1;
    }

    public async Task<bool> SaveDepartment(DepartmentForm input, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql(input.Id == 0
            ? "INSERT INTO departments (name) VALUES (@name)"
            : "UPDATE departments SET name=@name WHERE id=@id", ("name", input.Name.Trim()), ("id", input.Id));
        return await query.ExecuteNonQueryAsync(token) == 1;
    }

    public async Task<bool> SaveLeaveType(LeaveTypeForm input, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        if (input.Id > 0)
        {
            await using var update = connection.Sql("UPDATE leave_types SET name=@name, default_days=@days WHERE id=@id",
                ("id", input.Id), ("name", input.Name.Trim()), ("days", input.DefaultDays));
            return await update.ExecuteNonQueryAsync(token) == 1;
        }

        await using var transaction = await connection.BeginTransactionAsync(token);
        await using var insert = connection.Sql("INSERT INTO leave_types (name, default_days) VALUES (@name, @days)",
            ("name", input.Name.Trim()), ("days", input.DefaultDays));
        insert.Transaction = transaction;
        await insert.ExecuteNonQueryAsync(token);
        await using var balance = connection.Sql("""
            INSERT INTO leave_balances (employee_id, leave_type_id, remaining_days)
            SELECT id, @type, @days FROM employees
            """, ("type", insert.LastInsertedId), ("days", input.DefaultDays));
        balance.Transaction = transaction;
        await balance.ExecuteNonQueryAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }

    public async Task<bool> DeleteCatalogItem(bool isLeaveType, int id, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token);
        await using var query = connection.Sql(isLeaveType ? "DELETE FROM leave_types WHERE id=@id"
            : "DELETE FROM departments WHERE id=@id", ("id", id));
        return await query.ExecuteNonQueryAsync(token) == 1;
    }

    private static Employee MapEmployee(MySqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2),
        r.GetString(3), r.GetInt32(4), r.GetString(5), r.Date(6), r.GetString(7), r.GetBoolean(8), r.GetInt32(9));
}
