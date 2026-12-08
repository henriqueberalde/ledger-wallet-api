using Wallet.Domain.Accounts;
using Wallet.Domain.Common;

namespace Wallet.Domain.Tests.Accounts;

public class OwnerNameTests
{
    private const string RequiredMessage = "Owner name is required.";
    private const string TooLongMessage = "Owner name must be at most 200 characters.";
    private const string ControlCharacterMessage = "Owner name must not contain control characters.";
    private const string OwnerNameField = "OwnerName";

    private const int MaxCodePoints = 200;
    private const string Emoji = "\U0001F600";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(199)]
    [InlineData(200)]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameBoundaries")]
    public void TryCreate_accepts_names_up_to_200_characters(int length)
    {
        var input = new string('a', length);

        var created = OwnerName.TryCreate(input, out var name, out var error);

        Assert.True(created);
        Assert.Null(error);
        Assert.NotNull(name);
        Assert.Equal(input, name.Value);
    }

    [Theory]
    [InlineData(201)]
    [InlineData(202)]
    [InlineData(1000)]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameBoundaries")]
    public void TryCreate_rejects_names_over_200_characters(int length)
    {
        var created = OwnerName.TryCreate(new string('a', length), out var name, out var error);

        Assert.False(created);
        Assert.Null(name);
        Assert.Equal(TooLongMessage, error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData("\t\n\r\t")]
    [InlineData(" \t \n ")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameBoundaries")]
    public void TryCreate_reports_a_missing_or_blank_name_as_required(string? input)
    {
        var created = OwnerName.TryCreate(input, out var name, out var error);

        Assert.False(created);
        Assert.Null(name);
        Assert.Equal(RequiredMessage, error);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void TryCreate_stores_the_trimmed_name()
    {
        var created = OwnerName.TryCreate("  Maria Silva  ", out var name, out _);

        Assert.True(created);
        Assert.Equal("Maria Silva", name!.Value);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameBoundaries")]
    public void TryCreate_accepts_200_characters_surrounded_by_spaces()
    {
        var core = new string('b', MaxCodePoints);

        var created = OwnerName.TryCreate($"   {core}   ", out var name, out _);

        Assert.True(created);
        Assert.Equal(core, name!.Value);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void TryCreate_rejects_201_characters_that_remain_after_trimming()
    {
        var created = OwnerName.TryCreate($" {new string('b', MaxCodePoints + 1)} ", out _, out var error);

        Assert.False(created);
        Assert.Equal(TooLongMessage, error);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void TryCreate_keeps_inner_spaces_and_case()
    {
        var created = OwnerName.TryCreate("  mARIA   dA  sILVA ", out var name, out _);

        Assert.True(created);
        Assert.Equal("mARIA   dA  sILVA", name!.Value);
    }

    [Theory]
    [InlineData("João Conceição")]
    [InlineData("Zoë Müller")]
    [InlineData("山田 太郎")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameNonAscii")]
    public void TryCreate_returns_non_ascii_names_unchanged(string input)
    {
        var created = OwnerName.TryCreate(input, out var name, out _);

        Assert.True(created);
        Assert.Equal(input, name!.Value);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameNonAscii")]
    public void TryCreate_counts_a_surrogate_pair_as_one_character_and_accepts_200_code_points()
    {
        var input = new string('a', MaxCodePoints - 1) + Emoji;

        var created = OwnerName.TryCreate(input, out var name, out _);

        Assert.True(created);
        Assert.Equal(input, name!.Value);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-NameNonAscii")]
    public void TryCreate_rejects_201_code_points_when_the_last_is_a_surrogate_pair()
    {
        var input = new string('a', MaxCodePoints) + Emoji;

        var created = OwnerName.TryCreate(input, out var name, out var error);

        Assert.False(created);
        Assert.Null(name);
        Assert.Equal(TooLongMessage, error);
    }

    [Theory]
    [InlineData("Maria\0Silva")]
    [InlineData("Maria\tSilva")]
    [InlineData("Maria\nSilva")]
    [InlineData("Maria\rSilva")]
    [InlineData("Maria\u007FSilva")]
    [InlineData("Maria\u0085Silva")]
    [InlineData("Maria\u001FSilva")]
    [InlineData("\0Maria")]
    [InlineData("Maria\0")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-018")]
    [Trait("Requirement", "Edge-Case-NameControlCharacters")]
    public void TryCreate_rejects_a_name_with_a_control_character(string input)
    {
        var created = OwnerName.TryCreate(input, out var name, out var error);

        Assert.False(created);
        Assert.Null(name);
        Assert.Equal(ControlCharacterMessage, error);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void Parse_returns_the_trimmed_name_for_a_valid_value()
    {
        var name = OwnerName.Parse("  Maria Silva ");

        Assert.Equal("Maria Silva", name.Value);
    }

    [Theory]
    [InlineData("", RequiredMessage)]
    [InlineData("   ", RequiredMessage)]
    [InlineData("Maria\tSilva", ControlCharacterMessage)]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "FR-018")]
    public void Parse_throws_one_owner_name_failure_for_an_invalid_value(string input, string expectedMessage)
    {
        var exception = Assert.Throws<DomainValidationException>(() => OwnerName.Parse(input));

        var failure = Assert.Single(exception.Failures);
        Assert.Equal(OwnerNameField, failure.Field);
        Assert.Equal(expectedMessage, failure.Message);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-004")]
    public void Parse_throws_one_owner_name_failure_for_a_name_over_200_characters()
    {
        var exception = Assert.Throws<DomainValidationException>(() => OwnerName.Parse(new string('a', MaxCodePoints + 1)));

        var failure = Assert.Single(exception.Failures);
        Assert.Equal(OwnerNameField, failure.Field);
        Assert.Equal(TooLongMessage, failure.Message);
    }
}
