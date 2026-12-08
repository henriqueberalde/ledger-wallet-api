using System.Buffers.Binary;
using Wallet.Domain.Accounts;
using Wallet.Domain.Common;

namespace Wallet.Domain.Tests.Accounts;

public class AccountTests
{
    private const string ValidName = "Maria Silva";
    private const string ValidCpf = "52998224725";
    private const string InvalidCpf = "52998224715";
    private const string NameRequiredMessage = "Owner name is required.";
    private const string DocumentInvalidMessage = "Owner document must be a valid CPF of exactly 11 digits.";
    private const string DocumentRequiredMessage = "Owner document is required.";
    private const string OwnerNameField = "OwnerName";
    private const string OwnerDocumentField = "OwnerDocument";

    private static readonly DateTimeOffset Now = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Requirement", "BR-07")]
    [Trait("Requirement", "FR-003")]
    public void Open_starts_with_a_balance_of_exactly_zero_with_four_decimals()
    {
        var account = Account.Open(ValidName, ValidCpf, Now);

        Assert.Equal(0.0000m, account.Balance);
        Assert.Equal(4, account.Balance.Scale);
    }

    [Fact]
    [Trait("Requirement", "FR-002")]
    public void Open_truncates_the_timestamp_to_whole_milliseconds()
    {
        var now = new DateTimeOffset(2026, 12, 7, 15, 0, 0, TimeSpan.Zero).AddTicks(1234567);

        var account = Account.Open(ValidName, ValidCpf, now);

        var expected = new DateTimeOffset(2026, 12, 7, 15, 0, 0, 123, TimeSpan.Zero);
        Assert.Equal(expected, account.CreatedAt);
        Assert.Equal(account.CreatedAt, account.UpdatedAt);
    }

    [Fact]
    [Trait("Requirement", "FR-002")]
    public void Open_converts_a_local_offset_to_utc_keeping_the_same_instant()
    {
        var now = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.FromHours(-3));

        var account = Account.Open(ValidName, ValidCpf, now);

        Assert.Equal(now, account.CreatedAt);
        Assert.Equal(TimeSpan.Zero, account.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, account.UpdatedAt.Offset);
        Assert.Equal(account.CreatedAt, account.UpdatedAt);
    }

    [Fact]
    [Trait("Requirement", "FR-002")]
    public void Open_keeps_a_timestamp_that_is_already_in_whole_milliseconds()
    {
        var account = Account.Open(ValidName, ValidCpf, Now);

        Assert.Equal(Now, account.CreatedAt);
        Assert.Equal(Now, account.UpdatedAt);
    }

    [Fact]
    [Trait("Requirement", "FR-002")]
    public void Open_creates_a_version_7_id_whose_embedded_timestamp_equals_created_at()
    {
        var now = Now.AddTicks(1234567);

        var account = Account.Open(ValidName, ValidCpf, now);

        Assert.Equal(7, account.Id.Version);
        Assert.Equal(account.CreatedAt.ToUnixTimeMilliseconds(), EmbeddedUnixMilliseconds(account.Id));
    }

    [Fact]
    [Trait("Requirement", "FR-002")]
    [Trait("Requirement", "US1-AS2")]
    public void Open_gives_a_later_account_an_id_that_sorts_after_the_earlier_one()
    {
        var first = Account.Open(ValidName, ValidCpf, Now);
        var second = Account.Open(ValidName, "11144477735", Now.AddMilliseconds(1));

        var firstText = first.Id.ToString("D");
        var secondText = second.Id.ToString("D");

        Assert.True(string.CompareOrdinal(firstText, secondText) < 0);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "US1-AS5")]
    public void Open_reports_both_invalid_fields_in_one_exception()
    {
        var exception = Assert.Throws<DomainValidationException>(() => Account.Open("   ", InvalidCpf, Now));

        Assert.Equal(2, exception.Failures.Count);
        Assert.Contains(exception.Failures, failure => failure == new ValidationFailure(OwnerNameField, NameRequiredMessage));
        Assert.Contains(exception.Failures, failure => failure == new ValidationFailure(OwnerDocumentField, DocumentInvalidMessage));
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "US1-AS5")]
    public void Open_reports_missing_values_for_both_fields()
    {
        var exception = Assert.Throws<DomainValidationException>(() => Account.Open(null, null, Now));

        Assert.Equal(2, exception.Failures.Count);
        Assert.Contains(exception.Failures, failure => failure == new ValidationFailure(OwnerNameField, NameRequiredMessage));
        Assert.Contains(exception.Failures, failure => failure == new ValidationFailure(OwnerDocumentField, DocumentRequiredMessage));
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void Open_reports_only_the_owner_name_when_only_the_name_is_invalid()
    {
        var exception = Assert.Throws<DomainValidationException>(() => Account.Open("Maria\tSilva", ValidCpf, Now));

        var failure = Assert.Single(exception.Failures);
        Assert.Equal(OwnerNameField, failure.Field);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    public void Open_reports_only_the_owner_document_when_only_the_cpf_is_invalid()
    {
        var exception = Assert.Throws<DomainValidationException>(() => Account.Open(ValidName, InvalidCpf, Now));

        var failure = Assert.Single(exception.Failures);
        Assert.Equal(OwnerDocumentField, failure.Field);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void Open_stores_the_trimmed_name_and_the_cpf_as_received()
    {
        var account = Account.Open("  Maria Silva  ", ValidCpf, Now);

        Assert.Equal("Maria Silva", account.OwnerName.Value);
        Assert.Equal(ValidCpf, account.OwnerDocument.Value);
    }

    private static long EmbeddedUnixMilliseconds(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);
        return BinaryPrimitives.ReadInt64BigEndian(bytes) >> 16;
    }
}
