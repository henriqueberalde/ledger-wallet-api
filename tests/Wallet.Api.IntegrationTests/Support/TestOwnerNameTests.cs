namespace Wallet.Api.IntegrationTests.Support;

public class TestOwnerNameTests
{
    private const int SampleSize = 1_200;
    private const int TooLongLength = 201;

    [Fact]
    public void Generated_names_are_unique_and_none_is_a_prefix_of_another()
    {
        var names = Enumerable.Range(0, SampleSize)
            .SelectMany(_ => new[] { TestOwnerName.Next(), TestOwnerName.NextTooLong() })
            .ToList();

        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
        foreach (var name in names)
        {
            Assert.DoesNotContain(names, other => !ReferenceEquals(other, name) && other.StartsWith(name, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void No_too_long_marker_is_a_prefix_of_any_other_generated_name()
    {
        var names = Enumerable.Range(0, SampleSize)
            .SelectMany(_ => new[] { TestOwnerName.Next(), TestOwnerName.NextTooLong() })
            .ToList();

        Assert.Empty(MarkersThatPrefixAnotherName(names));
    }

    [Fact]
    public void Marker_check_detects_a_marker_without_a_terminator()
    {
        var names = new[] { "TooLongMarker1" + new string('x', 187), "TooLongMarker10-" + new string('x', 185) };

        Assert.Single(MarkersThatPrefixAnotherName(names), "TooLongMarker1");
    }

    [Fact]
    public void Marker_check_accepts_terminated_markers()
    {
        var names = new[] { "TooLongMarker1-" + new string('x', 186), "TooLongMarker10-" + new string('x', 185) };

        Assert.Empty(MarkersThatPrefixAnotherName(names));
    }

    [Fact]
    public void Next_returns_a_trimmed_name_of_at_most_200_characters()
    {
        var name = TestOwnerName.Next();

        Assert.Equal(name.Trim(), name);
        Assert.InRange(name.Length, 1, 200);
    }

    [Fact]
    public void NextTooLong_returns_exactly_201_characters_starting_with_its_marker()
    {
        var name = TestOwnerName.NextTooLong();

        Assert.Equal(TooLongLength, name.Length);
        Assert.StartsWith(TestOwnerName.TooLongMarkerPrefix, name, StringComparison.Ordinal);
        Assert.Contains('-', name);
    }

    private static List<string> MarkersThatPrefixAnotherName(IReadOnlyList<string> names)
    {
        var offenders = new List<string>();
        foreach (var name in names.Where(n => n.StartsWith(TestOwnerName.TooLongMarkerPrefix, StringComparison.Ordinal)))
        {
            var end = TestOwnerName.TooLongMarkerPrefix.Length;
            while (char.IsAsciiDigit(name[end]))
            {
                end++;
            }

            var marker = name[end] == '-' ? name[..(end + 1)] : name[..end];
            if (names.Any(other => !ReferenceEquals(other, name) && other.StartsWith(marker, StringComparison.Ordinal)))
            {
                offenders.Add(marker);
            }
        }

        return offenders;
    }
}
