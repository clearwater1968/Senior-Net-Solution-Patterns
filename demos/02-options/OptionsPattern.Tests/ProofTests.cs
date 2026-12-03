using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OptionsPattern.Tests.Naive;
using Xunit;

namespace OptionsPattern.Tests;

public class ProofTests
{
    [Fact]
    public async Task Without_ValidateOnStart_bad_config_fails_on_first_quote()
    {
        var builder = HostWithMissingThreshold();
        builder.Services.AddNaiveShipping(builder.Configuration);
        using var host = builder.Build();

        // The app starts and looks healthy: nothing has read ShippingOptions yet.
        await host.StartAsync(TestContext.Current.CancellationToken);

        // The first customer to ask for a quote is the one who finds the missing setting.
        var calculator = host.Services.GetRequiredService<ShippingCalculator>();
        var failure = Assert.Throws<OptionsValidationException>(() => calculator.Quote(orderTotal: 40m));
        Assert.Contains("FreeShippingThreshold", failure.Message);

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task With_ValidateOnStart_bad_config_stops_startup()
    {
        var builder = HostWithMissingThreshold();
        builder.Services.AddShipping(builder.Configuration);
        using var host = builder.Build();

        // The same bad configuration now stops the app before it takes any traffic:
        // the deployment fails, not the first customer.
        var failure = await Assert.ThrowsAsync<OptionsValidationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));
        Assert.Contains("FreeShippingThreshold", failure.Message);
    }

    // In-memory configuration with Shipping:FreeShippingThreshold missing,
    // as when one environment forgets to set it.
    private static HostApplicationBuilder HostWithMissingThreshold()
    {
        // Empty settings, so no appsettings.json or environment variable can fill the gap.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Shipping:FlatRate"] = "4.95",
        });
        return builder;
    }
}
