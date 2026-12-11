using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Npgsql;
using NpgsqlTypes;

[assembly: LambdaSerializer(
    typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace SalesWorker;

public sealed record QueueMessage(string SaleId, string Payload);

public class Function
{
    private readonly NpgsqlDataSource _dataSource;

    public Function()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Supabase")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__Supabase or DATABASE_URL on the worker Lambda.");
        }

        _dataSource = NpgsqlDataSource.Create(connectionString);
    }

    public async Task FunctionHandler(
        SQSEvent input,
        ILambdaContext context)
    {
        foreach (var record in input.Records)
        {
            // Deserialize the outer message published to SQS.
            var message = JsonSerializer.Deserialize<QueueMessage>(record.Body)
                ?? throw new InvalidOperationException("Invalid queue message.");

            // The payload property is itself JSON, so deserialize it a second time.
            using var payload = JsonDocument.Parse(message.Payload);
            var root = payload.RootElement;

            var total = ReadDecimal(root, "total");
            var lines = root.TryGetProperty("lines", out var linesElement)
                ? linesElement.GetRawText()
                : "[]";

            await using var connection = await _dataSource.OpenConnectionAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            // ON CONFLICT makes Lambda/SQS retries idempotent.
            await using (var insert = new NpgsqlCommand("""
                INSERT INTO accounting_entries
                    (sale_id, total, lines, status, created_at, updated_at)
                VALUES
                    (@sale_id, @total, @lines, 'pending', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
                ON CONFLICT (sale_id) DO NOTHING;
                """, connection, transaction))
            {
                insert.Parameters.AddWithValue("sale_id", message.SaleId);
                insert.Parameters.AddWithValue("total", total);
                insert.Parameters.Add(new NpgsqlParameter("lines", NpgsqlDbType.Jsonb)
                {
                    Value = lines
                });
                await insert.ExecuteNonQueryAsync();
            }

            // The accounting system can now read the pending accounting entry.
            await using (var update = new NpgsqlCommand("""
                UPDATE events
                SET status = 'processed',
                    processed_at = CURRENT_TIMESTAMP,
                    updated_at = CURRENT_TIMESTAMP
                WHERE sale_id = @sale_id;
                """, connection, transaction))
            {
                update.Parameters.AddWithValue("sale_id", message.SaleId);
                await update.ExecuteNonQueryAsync();
            }

            // Record the transition for audit and troubleshooting purposes.
            await using (var history = new NpgsqlCommand("""
                INSERT INTO event_history
                    (sale_id, from_status, to_status, message, attempt_number)
                VALUES
                    (@sale_id, 'queued', 'processed',
                     'Accounting entry created by SalesWorker.', 0);
                """, connection, transaction))
            {
                history.Parameters.AddWithValue("sale_id", message.SaleId);
                await history.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            context.Logger.LogInformation(
                "Created accounting entry for sale {SaleId} with total {Total}.",
                message.SaleId,
                total);
        }
    }

    private static decimal ReadDecimal(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
        {
            throw new InvalidDataException(
                $"The sale payload is missing '{propertyName}'.");
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String
            && decimal.TryParse(value.GetString(), out var textNumber))
        {
            return textNumber;
        }

        throw new InvalidDataException(
            $"The sale payload property '{propertyName}' must be a number.");
    }
}
