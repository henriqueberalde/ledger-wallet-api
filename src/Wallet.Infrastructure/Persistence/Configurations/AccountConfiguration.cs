using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Domain.Accounts;
using Wallet.Domain.Common;

namespace Wallet.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public const string TableName = "accounts";
    public const string OwnerDocumentUniqueIndexName = "ux_accounts_owner_document";

    private const int BalancePrecision = 19;
    private const int BalanceScale = 4;
    private const string BalanceDefaultSql = "0";
    private const string StoredRowViolatesRuleMessage = "A stored account row violates a domain rule.";
    private const string TimestampType = "timestamptz";

    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable(TableName, table =>
        {
            table.HasCheckConstraint("ck_accounts_balance_non_negative", "balance >= 0");
            table.HasCheckConstraint("ck_accounts_owner_document_digits", "owner_document ~ '^[0-9]{11}$'");
            table.HasCheckConstraint("ck_accounts_owner_name_not_blank", "btrim(owner_name) <> ''");
        });

        builder.HasKey(a => a.Id).HasName("pk_accounts");

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(a => a.OwnerName)
            .HasColumnName("owner_name")
            .HasColumnType($"varchar({OwnerName.MaxLength})")
            .HasConversion(name => name.Value, value => Rehydrate(value, OwnerName.Parse))
            .IsRequired();

        builder.Property(a => a.OwnerDocument)
            .HasColumnName("owner_document")
            .HasColumnType($"char({Cpf.Length})")
            .IsFixedLength()
            .HasConversion(cpf => cpf.Value, value => Rehydrate(value, Cpf.Parse))
            .IsRequired();

        builder.Property(a => a.Balance)
            .HasColumnName("balance")
            .HasPrecision(BalancePrecision, BalanceScale)
            .HasDefaultValueSql(BalanceDefaultSql)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType(TimestampType)
            .IsRequired();

        builder.Property(a => a.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType(TimestampType)
            .IsRequired();

        builder.HasIndex(a => a.OwnerDocument)
            .IsUnique()
            .HasDatabaseName(OwnerDocumentUniqueIndexName);
    }

    private static T Rehydrate<T>(string stored, Func<string, T> parse)
    {
        try
        {
            return parse(stored);
        }
        catch (DomainValidationException exception)
        {
            throw new InvalidOperationException(StoredRowViolatesRuleMessage, exception);
        }
    }
}
