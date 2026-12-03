using System.Reflection;
using NetArchTest.Rules;
using Xunit;
using TestResult = NetArchTest.Rules.TestResult;

namespace VerticalSlices.Tests;

public class ProofTests
{
    [Fact]
    public void Without_slice_boundaries_cancel_order_depends_on_place_order()
    {
        var result = CheckNoDependenciesBetweenSlices(typeof(ProofTests).Assembly, "VerticalSlices.Tests.Naive.Features");

        Assert.False(result.IsSuccessful);
        Assert.Contains(result.FailingTypes, type => type.Name == "NaiveCancelOrderHandler");
    }

    private static TestResult CheckNoDependenciesBetweenSlices(Assembly assembly, string featuresNamespace) =>
        Types.InAssembly(assembly)
            .Slice().ByNamespacePrefix(featuresNamespace)
            .Should().NotHaveDependenciesBetweenSlices()
            .GetResult();
}
