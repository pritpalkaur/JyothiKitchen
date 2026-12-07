using System.Reflection;
using Shouldly;

namespace FoodOrdering.Tests.Architecture;

/// <summary>Guards the Clean Architecture dependency rule: inner layers never reference outer layers.</summary>
public class LayerDependencyTests
{
    private static IEnumerable<string> ReferencedProjectNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(n => n.StartsWith("FoodOrdering.", StringComparison.Ordinal));

    [Fact]
    public void Domain_HasNoProjectDependencies() =>
        ReferencedProjectNames(typeof(Domain.AssemblyReference).Assembly).ShouldBeEmpty();

    [Fact]
    public void Application_DependsOnlyOnDomain()
    {
        ReferencedProjectNames(typeof(Application.AssemblyReference).Assembly)
            .ShouldAllBe(n => n == "FoodOrdering.Domain");
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnApi() =>
        ReferencedProjectNames(typeof(Infrastructure.AssemblyReference).Assembly)
            .ShouldNotContain("FoodOrdering.Api");
}
