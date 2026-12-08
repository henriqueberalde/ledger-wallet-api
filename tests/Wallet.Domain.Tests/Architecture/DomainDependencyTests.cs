using System.Reflection;

namespace Wallet.Domain.Tests.Architecture;

public class DomainDependencyTests
{
    private const string DomainAssemblyName = "Wallet.Domain";

    private static readonly string[] AllowedExactNames = ["netstandard", "mscorlib"];

    [Fact]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "FR-006")]
    public void Domain_assembly_references_only_base_class_library_assemblies()
    {
        var domain = Assembly.Load(DomainAssemblyName);

        var offenders = domain.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !IsBaseClassLibrary(name))
            .ToArray();

        Assert.Empty(offenders);
    }

    private static bool IsBaseClassLibrary(string name) =>
        name.StartsWith("System.", StringComparison.Ordinal)
        || name == "System"
        || AllowedExactNames.Contains(name, StringComparer.Ordinal);
}
