using System.Reflection;
using NetArchTest.Rules;
using VerticalSlices.Orders;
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

    [Fact]
    public void With_slice_boundaries_no_feature_depends_on_another()
    {
        var result = CheckNoDependenciesBetweenSlices(typeof(Order).Assembly, "VerticalSlices.Features");

        Assert.True(result.IsSuccessful,
            "Feature slices must not reference each other, public types included. " +
            "Move what both need to VerticalSlices.Orders. Offending types: " +
            string.Join(", ", result.FailingTypes.Select(type => type.FullName)));
    }

    // The one rule both tests run, so the rule seen failing on the naive slices is the rule that passes on the demo.
    // Each namespace under featuresNamespace (PlaceOrder, CancelOrder) is a slice; types outside it, such as
    // VerticalSlices.Orders and Program, belong to no slice and any slice may use them.
    private static TestResult CheckNoDependenciesBetweenSlices(Assembly assembly, string featuresNamespace)
    {
        // PATTERN: any reference counts, public types included, because public types are where slices couple in practice.
        // Both slices live in one assembly, so C#'s internal can't keep them apart: only a test like this one can.
        var result = Types.InAssembly(assembly)
            .Slice().ByNamespacePrefix(featuresNamespace)
            .Should().NotHaveDependenciesBetweenSlices()
            .GetResult();

        // A rule that finds no slices passes by checking nothing, for example after a typo in the namespace.
        Assert.NotEmpty(Types.InAssembly(assembly).That().ResideInNamespace(featuresNamespace).GetTypes());
        return result;
    }
}
