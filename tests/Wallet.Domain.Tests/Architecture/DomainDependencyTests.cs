using System.Reflection;
using Xunit;

namespace Wallet.Domain.Tests.Architecture;

public class DomainDependencyTests
{
    private const string DomainAssemblyName = "Wallet.Domain";

    [Fact]
    [Trait("Requirement", "FR-005")]
    [Trait("Requirement", "FR-006")]
    public void Domain_assembly_references_only_base_class_library_assemblies()
    {
        var domain = Assembly.Load(new AssemblyName(DomainAssemblyName));

        var nonBcl = domain
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => !IsBaseClassLibrary(name))
            .ToList();

        Assert.Empty(nonBcl);
    }

    private static bool IsBaseClassLibrary(string name) =>
        name.StartsWith("System.", StringComparison.Ordinal)
        || name == "System"
        || name == "netstandard"
        || name == "mscorlib";
}
