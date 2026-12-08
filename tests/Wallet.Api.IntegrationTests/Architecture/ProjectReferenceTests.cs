using System.Xml.Linq;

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
    public void Project_references_exactly_the_inward_layers(string project, string[] expected)
    {
        var actual = Items(Load(project), "ProjectReference")
            .Select(element => Path.GetFileNameWithoutExtension(
                ((string)element.Attribute("Include")!).Replace('\\', '/')))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected.Order(StringComparer.Ordinal).ToArray(), actual);
    }

    [Fact]
    [Trait("Requirement", "FR-006")]
    [Trait("Requirement", "SC-005")]
    public void Domain_project_has_no_package_or_framework_references()
    {
        var document = Load(Domain);

        Assert.Empty(Items(document, "PackageReference"));
        Assert.Empty(Items(document, "FrameworkReference"));
    }

    [Theory]
    [InlineData("Directory.Build.props")]
    [InlineData("Directory.Packages.props")]
    [Trait("Requirement", "FR-006")]
    [Trait("Requirement", "SC-005")]
    public void Shared_build_files_inject_no_references_into_projects(string fileName)
    {
        var document = XDocument.Load(System.IO.Path.Combine(RepositoryRoot.Path, fileName));

        Assert.Empty(Items(document, "PackageReference"));
        Assert.Empty(Items(document, "GlobalPackageReference"));
        Assert.Empty(Items(document, "ProjectReference"));
    }

    [Fact]
    [Trait("Requirement", "FR-006")]
    public void Item_lookup_ignores_the_xml_namespace()
    {
        var document = XDocument.Parse(
            """
            <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <ItemGroup>
                <PackageReference Include="Some.Package" />
                <ProjectReference Include="..\Other\Other.csproj" />
              </ItemGroup>
            </Project>
            """);

        Assert.Single(Items(document, "PackageReference"));
        Assert.Single(Items(document, "ProjectReference"));
    }

    [Theory]
    [InlineData("src/Wallet.Domain/Wallet.Domain.csproj")]
    [InlineData("src/Wallet.Application/Wallet.Application.csproj")]
    [InlineData("src/Wallet.Infrastructure/Wallet.Infrastructure.csproj")]
    [InlineData("src/Wallet.Api/Wallet.Api.csproj")]
    [InlineData("tests/Wallet.Domain.Tests/Wallet.Domain.Tests.csproj")]
    [InlineData("tests/Wallet.Api.IntegrationTests/Wallet.Api.IntegrationTests.csproj")]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "FR-006")]
    public void Solution_lists_project(string relativeProjectPath)
    {
        var solution = File.ReadAllText(System.IO.Path.Combine(RepositoryRoot.Path, "Wallet.sln"));

        Assert.Contains(relativeProjectPath.Replace('/', '\\'), solution, StringComparison.Ordinal);
    }

    private static IEnumerable<XElement> Items(XDocument document, string itemName) =>
        document.Descendants().Where(element => element.Name.LocalName == itemName);

    private static XDocument Load(string project) =>
        XDocument.Load(System.IO.Path.Combine(RepositoryRoot.Path, "src", project, $"{project}.csproj"));
}
