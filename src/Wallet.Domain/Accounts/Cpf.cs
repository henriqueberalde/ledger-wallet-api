using System.Diagnostics.CodeAnalysis;
using Wallet.Domain.Common;

namespace Wallet.Domain.Accounts;

public sealed record Cpf
{
    public const int Length = 11;
    private const string FieldName = "OwnerDocument";

    private const string RequiredMessage = "Owner document is required.";
    private const string InvalidMessage = "Owner document must be a valid CPF of exactly 11 digits.";
    private const int FirstDigitCount = 9;
    private const int SecondDigitCount = 10;
    private const int Modulus = 11;
    private const int MinimumNonZeroRemainder = 2;

    private Cpf(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static bool TryCreate(string? value, [NotNullWhen(true)] out Cpf? cpf, [NotNullWhen(false)] out string? error)
    {
        cpf = null;
        if (string.IsNullOrEmpty(value))
        {
            error = RequiredMessage;
            return false;
        }

        if (!IsValid(value))
        {
            error = InvalidMessage;
            return false;
        }

        cpf = new Cpf(value);
        error = null;
        return true;
    }

    public static Cpf Parse(string value)
    {
        if (TryCreate(value, out var cpf, out var error))
        {
            return cpf;
        }

        throw new DomainValidationException([new ValidationFailure(FieldName, error)]);
    }

    private static bool IsValid(string value)
    {
        if (value.Length != Length || !value.All(c => c is >= '0' and <= '9'))
        {
            return false;
        }

        if (value.All(c => c == value[0]))
        {
            return false;
        }

        return CheckDigit(value, FirstDigitCount) == value[FirstDigitCount] - '0'
            && CheckDigit(value, SecondDigitCount) == value[SecondDigitCount] - '0';
    }

    private static int CheckDigit(string value, int digitCount)
    {
        var sum = 0;
        for (var i = 0; i < digitCount; i++)
        {
            sum += (value[i] - '0') * (digitCount + 1 - i);
        }

        var remainder = sum % Modulus;
        return remainder < MinimumNonZeroRemainder ? 0 : Modulus - remainder;
    }
}
