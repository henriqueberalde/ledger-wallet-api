using Wallet.Domain.Common;

namespace Wallet.Domain.Accounts;

public sealed class Account
{
    private const decimal InitialBalance = 0.0000m;

    private Account()
    {
        OwnerName = null!;
        OwnerDocument = null!;
    }

    public Guid Id { get; private set; }

    public OwnerName OwnerName { get; private set; }

    public Cpf OwnerDocument { get; private set; }

    public decimal Balance { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Account Open(string? ownerName, string? ownerDocument, DateTimeOffset now)
    {
        var failures = new List<ValidationFailure>();

        if (!Accounts.OwnerName.TryCreate(ownerName, out var name, out var nameError))
        {
            failures.Add(new ValidationFailure(nameof(OwnerName), nameError));
        }

        if (!Cpf.TryCreate(ownerDocument, out var document, out var documentError))
        {
            failures.Add(new ValidationFailure(nameof(OwnerDocument), documentError));
        }

        if (failures.Count > 0)
        {
            throw new DomainValidationException(failures);
        }

        var createdAt = DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds());
        return new Account
        {
            Id = Guid.CreateVersion7(createdAt),
            OwnerName = name!,
            OwnerDocument = document!,
            Balance = InitialBalance,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };
    }
}
