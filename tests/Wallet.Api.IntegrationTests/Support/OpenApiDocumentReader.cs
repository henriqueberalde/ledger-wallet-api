using System.Text.Json;

namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// Reads an OpenAPI document and answers shape questions about it. Schemas are compared by shape,
/// never by component name: <c>$ref</c>s are resolved, <c>allOf</c> members are merged, and a schema
/// <c>type</c> is a set because OpenAPI 3.1 allows a string or an array of strings.
/// </summary>
public sealed class OpenApiDocumentReader : IDisposable
{
    private const int MaxReferenceDepth = 16;

    private readonly JsonDocument _document;

    private OpenApiDocumentReader(JsonDocument document) => _document = document;

    public JsonElement Root => _document.RootElement;

    public static async Task<OpenApiDocumentReader> LoadAsync(HttpClient client, string path, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(path, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return new OpenApiDocumentReader(JsonDocument.Parse(json));
    }

    public void Dispose() => _document.Dispose();

    public JsonElement Info => Root.GetProperty("info");

    public IReadOnlySet<string> PathKeys() => Names(Root.GetProperty("paths"));

    public JsonElement PathItem(string path) => Root.GetProperty("paths").GetProperty(path);

    public IReadOnlySet<string> OperationMethods(string path) =>
        PathItem(path).EnumerateObject()
            .Select(property => property.Name)
            .Where(name => name is "get" or "post" or "put" or "delete" or "patch" or "head" or "options" or "trace")
            .ToHashSet(StringComparer.Ordinal);

    public JsonElement Operation(string path, string method) => PathItem(path).GetProperty(method);

    public IReadOnlySet<string> ResponseCodes(JsonElement operation) => Names(operation.GetProperty("responses"));

    public JsonElement Response(JsonElement operation, string statusCode) =>
        Follow(operation.GetProperty("responses").GetProperty(statusCode));

    public IReadOnlySet<string> ContentTypes(JsonElement response) =>
        response.TryGetProperty("content", out var content) ? Names(content) : new HashSet<string>();

    public JsonElement ContentSchema(JsonElement responseOrBody, string mediaType) =>
        Resolve(responseOrBody.GetProperty("content").GetProperty(mediaType).GetProperty("schema"));

    public JsonElement RequestBody(JsonElement operation) => Follow(operation.GetProperty("requestBody"));

    public IReadOnlySet<string> Tags(JsonElement operation) =>
        operation.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString()!).ToHashSet(StringComparer.Ordinal);

    /// <summary>Resolves <c>$ref</c>s until a concrete schema (or other object) is reached.</summary>
    public JsonElement Resolve(JsonElement element) => Follow(element);

    public IReadOnlySet<string> Types(JsonElement schema)
    {
        var resolved = Resolve(schema);
        if (!resolved.TryGetProperty("type", out var type))
        {
            return new HashSet<string>();
        }

        return type.ValueKind == JsonValueKind.Array
            ? type.EnumerateArray().Select(item => item.GetString()!).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal) { type.GetString()! };
    }

    public string? Format(JsonElement schema) =>
        Resolve(schema).TryGetProperty("format", out var format) ? format.GetString() : null;

    /// <summary>Properties of a schema, including those contributed through <c>allOf</c>, each resolved.</summary>
    public IReadOnlyDictionary<string, JsonElement> Properties(JsonElement schema)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var part in Parts(schema))
        {
            if (part.TryGetProperty("properties", out var properties))
            {
                foreach (var property in properties.EnumerateObject())
                {
                    result[property.Name] = Resolve(property.Value);
                }
            }
        }

        return result;
    }

    /// <summary>Required property names of a schema, including those contributed through <c>allOf</c>.</summary>
    public IReadOnlySet<string> Required(JsonElement schema)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in Parts(schema))
        {
            if (part.TryGetProperty("required", out var required))
            {
                foreach (var name in required.EnumerateArray())
                {
                    result.Add(name.GetString()!);
                }
            }
        }

        return result;
    }

    private IEnumerable<JsonElement> Parts(JsonElement schema)
    {
        var resolved = Resolve(schema);
        yield return resolved;

        if (resolved.TryGetProperty("allOf", out var allOf))
        {
            foreach (var member in allOf.EnumerateArray())
            {
                foreach (var part in Parts(member))
                {
                    yield return part;
                }
            }
        }
    }

    private JsonElement Follow(JsonElement element)
    {
        var current = element;
        for (var depth = 0; depth < MaxReferenceDepth; depth++)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty("$ref", out var reference))
            {
                return current;
            }

            var target = reference.GetString()!;
            if (!target.StartsWith("#/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Only local references are supported but found '{target}'.");
            }

            current = Root;
            foreach (var segment in target[2..].Split('/'))
            {
                current = current.GetProperty(segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal));
            }
        }

        throw new InvalidOperationException("Reference chain is too deep or circular.");
    }

    private static HashSet<string> Names(JsonElement obj) =>
        obj.EnumerateObject().Select(property => property.Name).ToHashSet(StringComparer.Ordinal);

}
