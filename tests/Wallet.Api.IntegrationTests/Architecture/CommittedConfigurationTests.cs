using System.IO.Enumeration;
using System.Text.Json;

namespace Wallet.Api.IntegrationTests.Architecture;

public class CommittedConfigurationTests
{
    private const string ConnectionStringsSection = "ConnectionStrings";

    // Developer-local overrides are git-ignored (see the appsettings.*.local.json rule in .gitignore),
    // so they are never committed and must not fail the check on a developer machine.
    private const string GitIgnoredLocalSettingsPattern = "appsettings.*.local.json";

    [Fact]
    [Trait("Requirement", "FR-008")]
    public void No_committed_appsettings_file_contains_a_connection_string()
    {
        var sourceRoot = Path.Combine(RepositoryRoot.Path, "src");
        var separator = Path.DirectorySeparatorChar;

        var offenders = Directory
            .EnumerateFiles(sourceRoot, "appsettings*.json", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}bin{separator}") && !file.Contains($"{separator}obj{separator}"))
            .Where(file => !IsGitIgnoredLocalSettings(file))
            .Where(file => HasNonEmptyConnectionString(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(RepositoryRoot.Path, file))
            .ToArray();

        Assert.Empty(offenders);
    }

    [Theory]
    [InlineData("""{ "ConnectionStrings": { "Wallet": "Host=db" } }""", true)]
    [InlineData("""{ "connectionStrings": { "Wallet": "Host=db" } }""", true)]
    [InlineData("""{ "CONNECTIONSTRINGS": { "Wallet": "Host=db" } }""", true)]
    [InlineData("""{ "ConnectionStrings:Wallet": "Host=db" }""", true)]
    [InlineData("""{ "connectionstrings:wallet": "Host=db" }""", true)]
    [InlineData("""{ "ConnectionStrings": { "Wallet": "" } }""", false)]
    [InlineData("""{ "ConnectionStrings:Wallet": "" }""", false)]
    [InlineData("""{ "ConnectionStrings": {} }""", false)]
    [InlineData("""{ "Logging": { "Level": "Info" } }""", false)]
    [Trait("Requirement", "FR-008")]
    public void Connection_string_detection_is_case_insensitive_and_covers_flat_keys(string json, bool expected)
    {
        Assert.Equal(expected, HasNonEmptyConnectionString(json));
    }

    [Theory]
    [InlineData("appsettings.Development.local.json", true)]
    [InlineData("appsettings.local.json", false)]
    [InlineData("appsettings.Development.json", false)]
    [InlineData("appsettings.json", false)]
    [Trait("Requirement", "FR-008")]
    public void Git_ignored_local_settings_are_recognised(string fileName, bool expected)
    {
        Assert.Equal(expected, IsGitIgnoredLocalSettings(Path.Combine("src", "Wallet.Api", fileName)));
    }

    private static bool IsGitIgnoredLocalSettings(string file) =>
        FileSystemName.MatchesSimpleExpression(GitIgnoredLocalSettingsPattern, Path.GetFileName(file), ignoreCase: true);

    private static bool HasNonEmptyConnectionString(string json)
    {
        using var document = JsonDocument.Parse(
            json,
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var flatPrefix = ConnectionStringsSection + ":";

        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (string.Equals(property.Name, ConnectionStringsSection, StringComparison.OrdinalIgnoreCase))
            {
                if (property.Value.ValueKind == JsonValueKind.Object
                    && property.Value.EnumerateObject().Any(child => IsNonEmpty(child.Value)))
                {
                    return true;
                }
            }
            else if (property.Name.StartsWith(flatPrefix, StringComparison.OrdinalIgnoreCase)
                && IsNonEmpty(property.Value))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNonEmpty(JsonElement value) =>
        value.ValueKind == JsonValueKind.String
            ? !string.IsNullOrEmpty(value.GetString())
            : value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);
}
