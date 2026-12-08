using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Wallet.Domain.Common;

namespace Wallet.Domain.Accounts;

public sealed record OwnerName
{
    public const int MaxLength = 200;
    private const string FieldName = "OwnerName";

    private const string RequiredMessage = "Owner name is required.";
    private const string TooLongMessage = "Owner name must be at most 200 characters.";
    private const string ControlCharacterMessage = "Owner name must not contain control characters.";

    private OwnerName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static bool TryCreate(string? value, [NotNullWhen(true)] out OwnerName? ownerName, [NotNullWhen(false)] out string? error)
    {
        ownerName = null;
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            error = RequiredMessage;
            return false;
        }

        if (trimmed.EnumerateRunes().Count() > MaxLength)
        {
            error = TooLongMessage;
            return false;
        }

        if (trimmed.EnumerateRunes().Any(rune => Rune.GetUnicodeCategory(rune) == UnicodeCategory.Control))
        {
            error = ControlCharacterMessage;
            return false;
        }

        ownerName = new OwnerName(trimmed);
        error = null;
        return true;
    }

    public static OwnerName Parse(string value)
    {
        if (TryCreate(value, out var ownerName, out var error))
        {
            return ownerName;
        }

        throw new DomainValidationException([new ValidationFailure(FieldName, error)]);
    }
}
