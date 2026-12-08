using System.Text.Json;
using System.Xml.Linq;

namespace Wallet.Api.IntegrationTests.Architecture;

public class CodeStyleConfigurationTests
{
    private const string BuildPropsFile = "Directory.Build.props";
    private const string MigrationsGlob = "src/Wallet.Infrastructure/Persistence/Migrations/*.cs";
    private const string EfToolName = "dotnet-ef";
    private const string EfToolVersion = "10.0.15";

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Build_props_enforce_code_style_in_build()
    {
        Assert.Equal("true", LastBuildProperty("EnforceCodeStyleInBuild"), ignoreCase: true);
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Build_props_generate_the_documentation_file()
    {
        Assert.Equal("true", LastBuildProperty("GenerateDocumentationFile"), ignoreCase: true);
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Build_props_treat_warnings_as_errors()
    {
        Assert.Equal("true", LastBuildProperty("TreatWarningsAsErrors"), ignoreCase: true);
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Build_props_suppress_missing_xml_comment_warning_cs1591()
    {
        Assert.True(LastNoWarnContainsCs1591(LoadBuildProps()), $"The last NoWarn in {BuildPropsFile} does not include CS1591.");
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Build_props_guarded_properties_are_unconditional()
    {
        Assert.Empty(ConditionalGuardedProperties(LoadBuildProps()));
    }

    [Fact]
    [Trait("Requirement", "R1")]
    public void Build_props_condition_check_flags_conditions_on_the_property_or_its_group()
    {
        var onProperty = XDocument.Parse(
            "<Project><PropertyGroup><TreatWarningsAsErrors Condition=\"'$(CI)' == 'true'\">true</TreatWarningsAsErrors></PropertyGroup></Project>");
        var onGroup = XDocument.Parse(
            "<Project><PropertyGroup Condition=\"'$(CI)' == 'true'\"><NoWarn>CS1591</NoWarn></PropertyGroup></Project>");
        var clean = XDocument.Parse(
            "<Project><PropertyGroup><NoWarn>CS1591</NoWarn></PropertyGroup><PropertyGroup Condition=\"'$(CI)' == 'true'\"><Other>x</Other></PropertyGroup></Project>");

        Assert.Equal(["TreatWarningsAsErrors"], ConditionalGuardedProperties(onProperty));
        Assert.Equal(["NoWarn"], ConditionalGuardedProperties(onGroup));
        Assert.Empty(ConditionalGuardedProperties(clean));
    }

    [Fact]
    [Trait("Requirement", "R1")]
    public void Build_props_nowarn_check_uses_only_the_last_definition()
    {
        var overridden = XDocument.Parse(
            "<Project><PropertyGroup><NoWarn>$(NoWarn);CS1591</NoWarn></PropertyGroup><PropertyGroup><NoWarn>$(NoWarn);CS0168</NoWarn></PropertyGroup></Project>");
        var kept = XDocument.Parse(
            "<Project><PropertyGroup><NoWarn>CS0168</NoWarn></PropertyGroup><PropertyGroup><NoWarn>$(NoWarn);CS1591; CS0168</NoWarn></PropertyGroup></Project>");
        var missing = XDocument.Parse("<Project><PropertyGroup><Nullable>enable</Nullable></PropertyGroup></Project>");

        Assert.False(LastNoWarnContainsCs1591(overridden));
        Assert.True(LastNoWarnContainsCs1591(kept));
        Assert.False(LastNoWarnContainsCs1591(missing));
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Editorconfig_is_the_root_one()
    {
        var preamble = ParseEditorConfig().Single(section => section.Glob is null);

        Assert.Equal("true", preamble.Value("root"), ignoreCase: true);
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Editorconfig_reports_unused_usings_as_warning_or_error_for_cs_files()
    {
        var severities = ParseEditorConfig()
            .Where(section => section.Glob is not null && MatchesCSharpFiles(section.Glob))
            .Select(section => section.Value("dotnet_diagnostic.IDE0005.severity"))
            .OfType<string>()
            .ToArray();

        Assert.True(severities.Length > 0, ".editorconfig sets no dotnet_diagnostic.IDE0005.severity in a *.cs section.");
        Assert.All(severities, severity => Assert.Contains(severity, new[] { "warning", "error" }));
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Editorconfig_does_not_downgrade_style_diagnostics_in_any_section()
    {
        Assert.Empty(SeverityDowngrades(ParseEditorConfig()));
    }

    [Theory]
    [InlineData("[*.cs]\ndotnet_diagnostic.IDE0005.severity = none", 1)]
    [InlineData("[*.cs]\ndotnet_diagnostic.IDE0005.severity = warning\n[tests/**/*.cs]\ndotnet_diagnostic.IDE0005.severity = silent", 1)]
    [InlineData("[*.md]\ndotnet_diagnostic.IDE0005.severity = suggestion", 1)]
    [InlineData("[*.cs]\ndotnet_analyzer_diagnostic.severity = none", 1)]
    [InlineData("[*]\ndotnet_analyzer_diagnostic.category-Style.severity = Suggestion", 1)]
    [InlineData("[src/Wallet.Infrastructure/Persistence/Migrations/*.cs]\ngenerated_code = true\ndotnet_diagnostic.IDE0005.severity = none", 1)]
    [InlineData("[*.cs]\ndotnet_diagnostic.IDE0005.severity = warning\ndotnet_analyzer_diagnostic.category-Style.severity = error", 0)]
    [InlineData("[src/Wallet.Infrastructure/Persistence/Migrations/*.cs]\ngenerated_code = true", 0)]
    [InlineData("[*.cs]\ndotnet_diagnostic.IDE0001.severity = none", 0)]
    [Trait("Requirement", "R1")]
    public void Severity_downgrade_check_flags_quiet_severities(string editorConfig, int expectedViolations)
    {
        Assert.Equal(expectedViolations, SeverityDowngrades(ParseEditorConfigText(editorConfig).ToArray()).Count);
    }

    [Fact]
    [Trait("Requirement", "Principle-VII")]
    [Trait("Requirement", "R1")]
    public void Editorconfig_marks_ef_migrations_as_generated_code()
    {
        var migrations = ParseEditorConfig().Where(section => section.Glob == MigrationsGlob).ToArray();

        Assert.True(migrations.Length > 0, $".editorconfig has no [{MigrationsGlob}] section.");
        Assert.Equal("true", migrations.Last().Value("generated_code"), ignoreCase: true);
    }

    [Fact]
    [Trait("Requirement", "R4")]
    public void Tool_manifest_pins_dotnet_ef()
    {
        var path = RequireFile(Path.Combine(".config", "dotnet-tools.json"));

        using var document = JsonDocument.Parse(
            File.ReadAllText(path),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        Assert.True(
            document.RootElement.TryGetProperty("tools", out var tools) && tools.ValueKind == JsonValueKind.Object,
            ".config/dotnet-tools.json has no \"tools\" object.");
        Assert.True(
            tools.TryGetProperty(EfToolName, out var tool) && tool.ValueKind == JsonValueKind.Object,
            $".config/dotnet-tools.json does not list tool {EfToolName}.");

        var version = tool.TryGetProperty("version", out var versionElement) ? versionElement.GetString() : null;

        Assert.Equal(EfToolVersion, version);
    }

    [Theory]
    [InlineData("*.cs", true)]
    [InlineData("*.{cs,vb}", true)]
    [InlineData("*.{vb, cs}", true)]
    [InlineData("*.{vb,fs}", false)]
    [InlineData("*.csproj", false)]
    [InlineData("*.json", false)]
    [Trait("Requirement", "R1")]
    public void Glob_matching_recognises_cs_files(string glob, bool expected)
    {
        Assert.Equal(expected, MatchesCSharpFiles(glob));
    }

    [Fact]
    [Trait("Requirement", "R1")]
    public void Editorconfig_parsing_splits_sections_and_ignores_comments()
    {
        var sections = ParseEditorConfigText(
            """
            # comment
            root = true

            [*.cs]
            ; another comment
            dotnet_diagnostic.IDE0005.severity = warning
            """).ToArray();

        Assert.Equal(2, sections.Length);
        Assert.Null(sections[0].Glob);
        Assert.Equal("true", sections[0].Value("root"));
        Assert.Equal("*.cs", sections[1].Glob);
        Assert.Equal("warning", sections[1].Value("dotnet_diagnostic.IDE0005.severity"));
    }

    private static string RequireFile(string relativePath)
    {
        var path = Path.Combine(RepositoryRoot.Path, relativePath);

        Assert.True(File.Exists(path), $"Expected file '{relativePath}' at the repository root, but it does not exist.");

        return path;
    }

    private static readonly string[] GuardedProperties =
        ["EnforceCodeStyleInBuild", "GenerateDocumentationFile", "TreatWarningsAsErrors", "NoWarn"];

    private static readonly string[] QuietSeverities = ["none", "silent", "suggestion"];

    private static readonly string[] SeverityKeys =
    [
        "dotnet_diagnostic.IDE0005.severity",
        "dotnet_analyzer_diagnostic.severity",
        "dotnet_analyzer_diagnostic.category-Style.severity",
    ];

    private static XDocument LoadBuildProps() => XDocument.Load(RequireFile(BuildPropsFile));

    private static XElement[] PropertyElements(XDocument document, string name) =>
        document
            .Descendants()
            .Where(element => element.Name.LocalName == name && element.Parent?.Name.LocalName == "PropertyGroup")
            .ToArray();

    private static string[] BuildProperties(string name) =>
        PropertyElements(LoadBuildProps(), name).Select(element => element.Value.Trim()).ToArray();

    private static List<string> ConditionalGuardedProperties(XDocument document) =>
        GuardedProperties
            .SelectMany(name => PropertyElements(document, name))
            .Where(element => element.Attribute("Condition") is not null || element.Parent?.Attribute("Condition") is not null)
            .Select(element => element.Name.LocalName)
            .ToList();

    private static bool LastNoWarnContainsCs1591(XDocument document)
    {
        var definitions = PropertyElements(document, "NoWarn");

        return definitions.Length > 0
            && definitions[^1].Value
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Contains("CS1591", StringComparer.Ordinal);
    }

    private static List<string> SeverityDowngrades(IEnumerable<EditorConfigSection> sections) =>
        sections
            .SelectMany(section => SeverityKeys
                .Where(key => section.Value(key) is { } value
                    && QuietSeverities.Contains(value, StringComparer.OrdinalIgnoreCase))
                .Select(key => $"[{section.Glob}] {key} = {section.Value(key)}"))
            .ToList();

    private static string LastBuildProperty(string name)
    {
        var values = BuildProperties(name);

        Assert.True(values.Length > 0, $"{BuildPropsFile} does not set {name}.");

        return values[^1];
    }

    private static bool MatchesCSharpFiles(string glob)
    {
        if (glob == "*.cs")
        {
            return true;
        }

        const string prefix = "*.{";

        return glob.StartsWith(prefix, StringComparison.Ordinal)
            && glob.EndsWith('}')
            && glob[prefix.Length..^1]
                .Split(',', StringSplitOptions.TrimEntries)
                .Contains("cs", StringComparer.Ordinal);
    }

    private static EditorConfigSection[] ParseEditorConfig() =>
        ParseEditorConfigText(File.ReadAllText(RequireFile(".editorconfig"))).ToArray();

    private static IEnumerable<EditorConfigSection> ParseEditorConfigText(string text)
    {
        var current = new EditorConfigSection(null);

        foreach (var rawLine in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = rawLine.Trim();

            if (line.Length == 0 || line[0] is '#' or ';')
            {
                continue;
            }

            if (line[0] == '[' && line[^1] == ']')
            {
                yield return current;
                current = new EditorConfigSection(line[1..^1].Trim());
                continue;
            }

            var separator = line.IndexOf('=');

            if (separator > 0)
            {
                current.Properties[line[..separator].Trim()] = line[(separator + 1)..].Trim();
            }
        }

        yield return current;
    }

    private sealed class EditorConfigSection(string? glob)
    {
        public string? Glob { get; } = glob;

        public Dictionary<string, string> Properties { get; } = new(StringComparer.OrdinalIgnoreCase);

        public string? Value(string key) => Properties.GetValueOrDefault(key);
    }
}
