using System.Globalization;

namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// Fresh owner names for tests, so assertions can be scoped to a test's own rows.
/// Next() names have a fixed width, so none is a prefix of another: count them with
/// AccountRows.CountByOwnerNameAsync (exact match). NextTooLong() names end in "-" after a
/// unique counter, so none is a prefix of another either: count them with
/// AccountRows.CountByOwnerNamePrefixAsync using the marker (the name up to and including "-").
/// </summary>
public static class TestOwnerName
{
    public const string Prefix = "Test Owner ";
    private const string CounterFormat = "D9";
    public const string TooLongMarkerPrefix = "TooLongMarker";
    private const int TooLongLength = 201;

    private static long _counter;

    public static string Next() =>
        Prefix + Interlocked.Increment(ref _counter).ToString(CounterFormat, CultureInfo.InvariantCulture);

    public static string NextTooLong()
    {
        var marker = TooLongMarkerPrefix + Interlocked.Increment(ref _counter).ToString(CultureInfo.InvariantCulture) + "-";
        return marker.PadRight(TooLongLength, 'x');
    }
}
