using Npgsql;
using NpgsqlTypes;

namespace Receiver.Api.Services;

/// <summary>
/// Persists webhook events and their processing status in Supabase PostgreSQL.
/// </summary>
public sealed class EventStore : IEventStore, IDisposable
{
    private readonly NpgsqlDataSource _dataSource;

    public EventStore(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Supabase")
            ?? configuration["DATABASE_URL"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "A Supabase connection string is required in ConnectionStrings:Supabase or DATABASE_URL.");
        }

        _dataSource = NpgsqlDataSource.Create(connectionString);
    }

    public async Task<bool> TryRecordAsync(
        string saleId,
        string payload,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // ON CONFLICT makes retries safe when the same sale is delivered twice.
        const string sql = """
            INSERT INTO events (sale_id, status, payload)
            VALUES (@sale_id, 'received', @payload)
            ON CONFLICT (sale_id) DO NOTHING
            RETURNING sale_id;
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("sale_id", saleId);
        command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb)
        {
            Value = payload
        });

        var insertedSaleId = await command.ExecuteScalarAsync(cancellationToken);
        var isNew = insertedSaleId is not null;

        if (isNew)
        {
            await InsertHistoryAsync(
                connection,
                transaction,
                saleId,
                fromStatus: null,
                toStatus: "received",
                message: "Sale webhook received.",
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return isNew;
    }

    public async Task<EventRecord?> GetAsync(
        string saleId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT sale_id, status, payload::text, attempt_count, last_error
            FROM events
            WHERE sale_id = @sale_id;
            """;

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("sale_id", saleId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new EventRecord(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetInt32(3),
            reader.IsDBNull(4) ? null : reader.GetString(4));
    }

    public async Task UpdateStatusAsync(
        string saleId,
        string status,
        int? attemptCount = null,
        string? lastError = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string currentStatusSql = """
            SELECT status
            FROM events
            WHERE sale_id = @sale_id
            FOR UPDATE;
            """;

        string? previousStatus;
        await using (var currentStatus = new NpgsqlCommand(
            currentStatusSql,
            connection,
            transaction))
        {
            currentStatus.Parameters.AddWithValue("sale_id", saleId);
            previousStatus = await currentStatus.ExecuteScalarAsync(cancellationToken)
                as string;
        }

        // Preserve the previous attempt count when no new count is supplied.
        const string sql = """
            UPDATE events
            SET status = @status,
                attempt_count = COALESCE(@attempt_count, attempt_count),
                last_error = @last_error,
                updated_at = CURRENT_TIMESTAMP
            WHERE sale_id = @sale_id;
            """;

        await using (var command = new NpgsqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("sale_id", saleId);
            command.Parameters.AddWithValue("status", status);
            command.Parameters.AddWithValue(
                "attempt_count",
                (object?)attemptCount ?? DBNull.Value);
            command.Parameters.AddWithValue(
                "last_error",
                (object?)lastError ?? DBNull.Value);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        if (previousStatus is not null
            && !string.Equals(previousStatus, status, StringComparison.Ordinal))
        {
            await InsertHistoryAsync(
                connection,
                transaction,
                saleId,
                previousStatus,
                status,
                $"Event status changed from '{previousStatus}' to '{status}'.",
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task InsertHistoryAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string saleId,
        string? fromStatus,
        string toStatus,
        string message,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO event_history
                (sale_id, from_status, to_status, message, attempt_number)
            VALUES
                (@sale_id, @from_status, @to_status, @message, 0);
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("sale_id", saleId);
        command.Parameters.AddWithValue(
            "from_status",
            (object?)fromStatus ?? DBNull.Value);
        command.Parameters.AddWithValue("to_status", toStatus);
        command.Parameters.AddWithValue("message", message);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public void Dispose() => _dataSource.Dispose();
}
