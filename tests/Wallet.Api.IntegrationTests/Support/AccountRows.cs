using Npgsql;

namespace Wallet.Api.IntegrationTests.Support;

/// <summary>Parameterised row queries against the accounts table. Raw SQL is test-only (plan, Complexity Tracking #1).</summary>
public static class AccountRows
{
    public static async Task<long> CountByOwnerDocumentAsync(string connectionString, string ownerDocument, CancellationToken cancellationToken) =>
        await ScalarAsync<long>(
            connectionString,
            "SELECT count(*) FROM accounts WHERE owner_document = @value",
            ownerDocument,
            cancellationToken);

    public static async Task<long> CountByOwnerNameAsync(string connectionString, string ownerName, CancellationToken cancellationToken) =>
        await ScalarAsync<long>(
            connectionString,
            "SELECT count(*) FROM accounts WHERE owner_name = @value",
            ownerName,
            cancellationToken);

    public static async Task<long> CountByOwnerNamePrefixAsync(string connectionString, string prefix, CancellationToken cancellationToken) =>
        await ScalarAsync<long>(
            connectionString,
            "SELECT count(*) FROM accounts WHERE starts_with(owner_name, @value)",
            prefix,
            cancellationToken);

    /// <summary>Balances of the rows with this owner document, formatted with the invariant culture (scale preserved).</summary>
    public static async Task<IReadOnlyList<string>> BalancesByOwnerDocumentAsync(string connectionString, string ownerDocument, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT balance FROM accounts WHERE owner_document = @value", connection);
        command.Parameters.AddWithValue("value", ownerDocument);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var balances = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            balances.Add(reader.GetDecimal(0).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return balances;
    }

    public static async Task<IReadOnlyList<string>> DuplicateOwnerDocumentsAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT owner_document FROM accounts GROUP BY owner_document HAVING count(*) > 1",
            connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var documents = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            documents.Add(reader.GetString(0));
        }

        return documents;
    }

    public static async Task<long> NegativeBalanceCountAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT count(*) FROM accounts WHERE balance < 0", connection);
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    /// <summary>Inserts a row directly, bypassing the domain (used to plant rows the API would never create).</summary>
    public static async Task InsertAsync(
        string connectionString,
        Guid id,
        string ownerName,
        string ownerDocument,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "INSERT INTO accounts (id, owner_name, owner_document, balance, created_at, updated_at) VALUES (@id, @name, @document, 0, now(), now())",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("name", ownerName);
        command.Parameters.AddWithValue("document", ownerDocument);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<T> ScalarAsync<T>(string connectionString, string sql, string value, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("value", value);
        return (T)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
