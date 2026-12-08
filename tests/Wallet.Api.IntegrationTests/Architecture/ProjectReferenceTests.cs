using System.Xml.Linq;
using Xunit;

namespace Wallet.Api.IntegrationTests.Architecture;

public class ProjectReferenceTests
{
    private const string Domain = "Wallet.Domain";
    private const string Application = "Wallet.Application";
    private const string Infrastructure = "Wallet.Infrastructure";
    private const string Api = "Wallet.Api";

    public static TheoryData<string, string[]> ExpectedReferences => new()
    {
        { Domain, [] },
        { Application, [Domain] },
        { Infrastructure, [Application] },
        { Api, [Application, Infrastructure] },
    };

    [Theory]
    [MemberData(nameof(ExpectedReferences))]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "SC-005")]
    public void Project_references_exactly_the_expected_layers(string project, string[] expected)
    {
        var actual = Load(project)
            .Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected.Order(StringComparer.Ordinal).ToArray(), actual);
    }

    [Fact]
    [Trait("Requirement", "FR-006")]
    public void Domain_project_has_no_package_or_framework_references()
    {
        var domain = Load(Domain);

        Assert.Empty(domain.Descendants("PackageReference"));
        Assert.Empty(domain.Descendants("FrameworkReference"));
    }

    [Theory]
    [InlineData("Wallet.Domain")]
    [InlineData("Wallet.Application")]
    [InlineData("Wallet.Infrastructure")]
    [InlineData("Wallet.Api")]
    [InlineData("Wallet.Domain.Tests")]
    [InlineData("Wallet.Api.IntegrationTests")]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "SC-005")]
    public void Solution_lists_project(string project)
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryRoot.Path, "Wallet.sln"));

        Assert.Contains($"\"{project}\", ", solution, StringComparison.Ordinal);
    }

    private static XDocument Load(string project) =>
        XDocument.Load(Path.Combine(RepositoryRoot.Path, "src", project, $"{project}.csproj"));
}
