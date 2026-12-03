namespace CiSmoke.Tests;

// Throwaway: proves the CI test step runs once a *.Tests.csproj exists (#21). Never merged.
public class SmokeTests
{
    [Fact]
    public void Ci_runs_the_test_step() => Assert.True(true);
}
