using System.Reflection;
using Xunit;

namespace IspManager.Tests.Architecture;
public class DependencyRuleTests
{
    [Fact]
    public void Domain_uses_no_ohter_IspManager_project() =>
        AssertUsesOnly("IspManager.Domain");

    [Fact]
    public void Application_uses_only_Domain() =>
        AssertUsesOnly("IspManager.Application", "IspManager.Domain");

    [Fact]
    public void Infrastructure_uses_only_Application_and_Domain() =>
        AssertUsesOnly("IspManager.Infrastructure", "IspManager.Application", "IspManager.Domain");

    private static void AssertUsesOnly(string assemblyName, params string[] allowed)
    {
        var assembly = Assembly.Load(assemblyName);

        var forbidden = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .OfType<string>()
            .Where(name => name.StartsWith("IspManager.", StringComparison.Ordinal))
            .Except(allowed)
            .ToList();

        Assert.Empty(forbidden);
    }
}