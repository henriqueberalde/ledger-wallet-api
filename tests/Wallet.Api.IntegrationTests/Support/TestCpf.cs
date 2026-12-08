namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// Fresh CPF values for tests. Check digits are computed here, independently of the production Cpf type.
/// </summary>
public static class TestCpf
{
    private const int DigitCount = 11;
    private const int BaseDigitCount = 9;
    private const long FirstBase = 100_000_001;
    private const string ReservedCpf = "52998224725";

    private static long _counter = FirstBase - 1;

    public static string Next()
    {
        while (true)
        {
            var baseDigits = NextBase();
            var first = CheckDigit(baseDigits, 10);
            var second = CheckDigit(baseDigits + first, 11);
            var candidate = baseDigits + first + second;

            if (!IsRepeatedDigit(candidate) && candidate != ReservedCpf)
            {
                return candidate;
            }
        }
    }

    public static string NextWithWrongCheckDigit()
    {
        var valid = Next();
        var wrongSecond = (valid[DigitCount - 1] - '0' + 1) % 10;
        return valid[..(DigitCount - 1)] + wrongSecond;
    }

    private static string NextBase() =>
        Interlocked.Increment(ref _counter).ToString("D9", System.Globalization.CultureInfo.InvariantCulture)[..BaseDigitCount];

    private static string CheckDigit(string digits, int firstWeight)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            sum += (digits[i] - '0') * (firstWeight - i);
        }

        var remainder = sum % 11;
        var digit = remainder < 2 ? 0 : 11 - remainder;
        return digit.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static bool IsRepeatedDigit(string value) => value.All(c => c == value[0]);
}
