using Wallet.Domain.Accounts;
using Wallet.Domain.Common;

namespace Wallet.Domain.Tests.Accounts;

public class CpfTests
{
    private const string ValidCpf = "52998224725";
    private const string InvalidMessage = "Owner document must be a valid CPF of exactly 11 digits.";
    private const string RequiredMessage = "Owner document is required.";
    private const string OwnerDocumentField = "OwnerDocument";

    private const string ArabicIndicDigits = "٠١٢٣٤٥٦٧٨٩";
    private const string FullWidthDigits = "０１２３４５６７８９";

    [Theory]
    [InlineData("52998224725")]
    [InlineData("11144477735")]
    [InlineData("00000000191")]
    [InlineData("12345678909")]
    [InlineData("22345678909")]
    [InlineData("12345678810")]
    [InlineData("10000000280")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "SC-003")]
    public void TryCreate_accepts_a_valid_cpf_and_keeps_the_value_exactly(string input)
    {
        var created = Cpf.TryCreate(input, out var cpf, out var error);

        Assert.True(created);
        Assert.Null(error);
        Assert.NotNull(cpf);
        Assert.Equal(input, cpf.Value);
    }

    [Theory]
    [InlineData("52998224715")]
    [InlineData("52998224724")]
    [InlineData("5299822472")]
    [InlineData("529982247250")]
    [InlineData("5299822472a")]
    [InlineData("529.982.247-25")]
    [InlineData(" 52998224725")]
    [InlineData("52998224725 ")]
    [InlineData("52998 224725")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "SC-003")]
    [Trait("Requirement", "Edge-Case-CpfFormatting")]
    public void TryCreate_rejects_an_invalid_cpf(string input)
    {
        var created = Cpf.TryCreate(input, out var cpf, out var error);

        Assert.False(created);
        Assert.Null(cpf);
        Assert.Equal(InvalidMessage, error);
    }

    [Theory]
    [InlineData(ArabicIndicDigits)]
    [InlineData(FullWidthDigits)]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "Edge-Case-CpfFormatting")]
    public void TryCreate_rejects_non_ascii_digits_of_a_valid_cpf(string digitSet)
    {
        var input = string.Concat(ValidCpf.Select(digit => digitSet[digit - '0']));

        var created = Cpf.TryCreate(input, out var cpf, out var error);

        Assert.False(created);
        Assert.Null(cpf);
        Assert.Equal(InvalidMessage, error);
    }

    [Theory]
    [InlineData('0')]
    [InlineData('1')]
    [InlineData('2')]
    [InlineData('3')]
    [InlineData('4')]
    [InlineData('5')]
    [InlineData('6')]
    [InlineData('7')]
    [InlineData('8')]
    [InlineData('9')]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "SC-003")]
    [Trait("Requirement", "Edge-Case-CpfRepeatedDigits")]
    public void TryCreate_rejects_a_single_digit_repeated_eleven_times(char digit)
    {
        var input = new string(digit, 11);

        var created = Cpf.TryCreate(input, out var cpf, out var error);

        Assert.False(created);
        Assert.Null(cpf);
        Assert.Equal(InvalidMessage, error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    public void TryCreate_reports_a_missing_cpf_as_required(string? input)
    {
        var created = Cpf.TryCreate(input, out var cpf, out var error);

        Assert.False(created);
        Assert.Null(cpf);
        Assert.Equal(RequiredMessage, error);
    }

    [Fact]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    public void Parse_returns_the_cpf_for_a_valid_value()
    {
        var cpf = Cpf.Parse(ValidCpf);

        Assert.Equal(ValidCpf, cpf.Value);
    }

    [Theory]
    [InlineData("52998224715")]
    [InlineData("11111111111")]
    [InlineData("529.982.247-25")]
    [Trait("Requirement", "BR-06")]
    [Trait("Requirement", "FR-005")]
    public void Parse_throws_one_owner_document_failure_for_an_invalid_value(string input)
    {
        var exception = Assert.Throws<DomainValidationException>(() => Cpf.Parse(input));

        var failure = Assert.Single(exception.Failures);
        Assert.Equal(OwnerDocumentField, failure.Field);
        Assert.Equal(InvalidMessage, failure.Message);
    }
}
