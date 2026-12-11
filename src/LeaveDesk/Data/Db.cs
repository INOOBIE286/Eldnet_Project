using MySqlConnector;

namespace LeaveDesk.Data;

internal static class Db
{
    public static MySqlCommand Sql(this MySqlConnection connection, string sql, params (string Name, object? Value)[] args)
    {
        var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in args)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    public static async Task<IReadOnlyList<T>> Read<T>(this MySqlCommand command, Func<MySqlDataReader, T> map,
        CancellationToken token)
    {
        await using var reader = await command.ExecuteReaderAsync(token);
        var rows = new List<T>();
        while (await reader.ReadAsync(token))
            rows.Add(map(reader));
        return rows;
    }

    public static string? Text(this MySqlDataReader reader, int column) =>
        reader.IsDBNull(column) ? null : reader.GetString(column);
    public static int? Number(this MySqlDataReader reader, int column) =>
        reader.IsDBNull(column) ? null : reader.GetInt32(column);
    public static DateOnly Date(this MySqlDataReader reader, int column) =>
        DateOnly.FromDateTime(reader.GetDateTime(column));
}
