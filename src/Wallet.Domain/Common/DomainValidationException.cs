namespace Wallet.Domain.Common;

public sealed class DomainValidationException : Exception
{
    private const string GenericMessage = "One or more domain validation rules failed.";

    public DomainValidationException(IReadOnlyList<ValidationFailure> failures)
        : base(GenericMessage)
    {
        ArgumentNullException.ThrowIfNull(failures);
        if (failures.Count == 0)
        {
            throw new ArgumentException("At least one validation failure is required.", nameof(failures));
        }

        Failures = failures.ToArray();
    }

    public IReadOnlyList<ValidationFailure> Failures { get; }
}
