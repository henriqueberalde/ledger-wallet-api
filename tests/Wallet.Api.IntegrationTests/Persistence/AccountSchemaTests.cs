using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Persistence;

[Trait("Requirement", "BR-06")]
[Trait("Requirement", "BR-03")]
[Trait("Requirement", "FR-008")]
[Trait("Requirement", "Principle-I")]
public class AccountSchemaTests(PostgreSqlContainerFixture database)
{
    private const string UniqueViolation = "23505";
    private const string CheckViolation = "23514";

    private const string InsertSql =
        "INSERT INTO accounts (id, owner_name, owner_document, balance, created_at, updated_at) " +
        "VALUES (@id, @name, @document, @balance, now(), now())";

    [Fact]
    public async Task Accounts_table_has_exactly_the_documented_columns()
    {
        var expected = new[]
        {
            new Column("id", "uuid", null, null, null, "NO", null),
            new Column("owner_name", "character varying", 200, null, null, "NO", null),
            new Column("owner_document", "character", 11, null, null, "NO", null),
            new Column("balance", "numeric", null, 19, 4, "NO", "0"),
            new Column("created_at", "timestamp with time zone", null, null, null, "NO", null),
            new Column("updated_at", "timestamp with time zone", null, null, null, "NO", null),
        };

        var actual = await ReadColumnsAsync();

        Assert.Equal(expected.OrderBy(c => c.Name), actual.OrderBy(c => c.Name));
    }

    [Fact]
    public async Task Accounts_table_has_primary_key_pk_accounts_on_id()
    {
        var definition = await ScalarStringAsync(
            "SELECT pg_get_constraintdef(c.oid) FROM pg_constraint c " +
            "WHERE c.conrelid = to_regclass('public.accounts') AND c.conname = 'pk_accounts' AND c.contype = 'p'");

        Assert.Equal("PRIMARY KEY (id)", definition);
    }

    [Fact]
    public async Task Accounts_table_has_unique_index_ux_accounts_owner_document()
    {
        var definition = await ScalarStringAsync(
            "SELECT indexdef FROM pg_indexes WHERE schemaname = 'public' AND tablename = 'accounts' " +
            "AND indexname = 'ux_accounts_owner_document'");

        Assert.NotNull(definition);
        Assert.Contains("CREATE UNIQUE INDEX", definition, StringComparison.Ordinal);
        Assert.Contains("(owner_document)", definition, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ck_accounts_balance_non_negative")]
    [InlineData("ck_accounts_owner_document_digits")]
    [InlineData("ck_accounts_owner_name_not_blank")]
    public async Task Accounts_table_has_the_check_constraint(string name)
    {
        var count = await ScalarStringAsync(
            "SELECT count(*)::text FROM pg_constraint " +
            $"WHERE conrelid = to_regclass('public.accounts') AND contype = 'c' AND conname = '{name}'");

        Assert.Equal("1", count);
    }

    [Fact]
    public async Task Second_insert_with_the_same_owner_document_violates_the_unique_index()
    {
        var cpf = TestCpf.Next();

        var exception = await InsertInRolledBackTransactionAsync(
            [(TestOwnerName.Next(), cpf, 0m), (TestOwnerName.Next(), cpf, 0m)]);

        Assert.Equal(UniqueViolation, exception.SqlState);
        Assert.Equal("ux_accounts_owner_document", exception.ConstraintName);
    }

    [Fact]
    public async Task Negative_balance_just_below_zero_violates_ck_accounts_balance_non_negative()
    {
        var exception = await InsertInRolledBackTransactionAsync([(TestOwnerName.Next(), TestCpf.Next(), -0.0001m)]);

        Assert.Equal(CheckViolation, exception.SqlState);
        Assert.Equal("ck_accounts_balance_non_negative", exception.ConstraintName);
    }

    [Fact]
    public async Task Owner_document_with_a_non_digit_violates_ck_accounts_owner_document_digits()
    {
        var exception = await InsertInRolledBackTransactionAsync([(TestOwnerName.Next(), "5299822472a", 0m)]);

        Assert.Equal(CheckViolation, exception.SqlState);
        Assert.Equal("ck_accounts_owner_document_digits", exception.ConstraintName);
    }

    [Fact]
    public async Task Blank_owner_name_violates_ck_accounts_owner_name_not_blank()
    {
        var exception = await InsertInRolledBackTransactionAsync([("   ", TestCpf.Next(), 0m)]);

        Assert.Equal(CheckViolation, exception.SqlState);
        Assert.Equal("ck_accounts_owner_name_not_blank", exception.ConstraintName);
    }

    [Fact]
    public async Task Row_with_zero_balance_is_accepted_and_the_rollback_leaves_nothing_behind()
    {
        var cpf = TestCpf.Next();
        await using var connection = await OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);

        await InsertAsync(connection, transaction, TestOwnerName.Next(), cpf, 0m);
        await transaction.RollbackAsync(TestContext.Current.CancellationToken);

        var count = await AccountRows.CountByOwnerDocumentAsync(database.ConnectionString, cpf, TestContext.Current.CancellationToken);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Model_has_no_pending_changes_against_the_migrations()
    {
        await using var context = database.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private async Task<string?> ScalarStringAsync(string sql)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (string?)await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<Column>> ReadColumnsAsync()
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT column_name, data_type, character_maximum_length, numeric_precision, numeric_scale, is_nullable, column_default " +
            "FROM information_schema.columns WHERE table_schema = 'public' AND table_name = 'accounts'",
            connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        var columns = new List<Column>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            columns.Add(new Column(
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6)));
        }

        return columns;
    }

    private async Task<PostgresException> InsertInRolledBackTransactionAsync(
        IEnumerable<(string Name, string Document, decimal Balance)> rows)
    {
        await using var connection = await OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);
        try
        {
            foreach (var (name, document, balance) in rows)
            {
                await InsertAsync(connection, transaction, name, document, balance);
            }
        }
        catch (PostgresException exception)
        {
            await transaction.RollbackAsync(TestContext.Current.CancellationToken);
            return exception;
        }

        await transaction.RollbackAsync(TestContext.Current.CancellationToken);
        throw new Xunit.Sdk.XunitException("Expected the database to reject the insert, but it was accepted.");
    }

    private static async Task InsertAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, string name, string document, decimal balance)
    {
        await using var command = new NpgsqlCommand(InsertSql, connection, transaction);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("document", document);
        command.Parameters.AddWithValue("balance", balance);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private sealed record Column(
        string Name, string DataType, int? CharLength, int? Precision, int? Scale, string Nullable, string? Default);
}
