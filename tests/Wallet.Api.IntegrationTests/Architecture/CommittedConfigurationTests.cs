using System.Text.Json;
using Xunit;

namespace Wallet.Api.IntegrationTests.Architecture;

public class CommittedConfigurationTests
{
    private const string ConnectionStringsSection = "ConnectionStrings";

    [Fact]
    [Trait("Requirement", "FR-008")]
    public void No_committed_appsettings_file_contains_a_connection_string_value()
    {
        var offenders = CommittedAppSettingsFiles()
            .Where(HasNonEmptyConnectionString)
            .Select(file => Path.GetRelativePath(RepositoryRoot.Path, file))
            .ToList();

        Assert.Empty(offenders);
    }

    private static IEnumerable<string> CommittedAppSettingsFiles()
    {
        var separator = Path.DirectorySeparatorChar;
        var source = Path.Combine(RepositoryRoot.Path, "src");

        return Directory
            .EnumerateFiles(source, "appsettings*.json", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal)
                        && !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal));
    }

    private static bool HasNonEmptyConnectionString(string file)
    {
        using var document = JsonDocument.Parse(
            File.ReadAllText(file),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty(ConnectionStringsSection, out var section)
            || section.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        return section
            .EnumerateObject()
            .Any(property => property.Value.ValueKind != JsonValueKind.Null
                          && !string.IsNullOrWhiteSpace(property.Value.ToString()));
    }
}
