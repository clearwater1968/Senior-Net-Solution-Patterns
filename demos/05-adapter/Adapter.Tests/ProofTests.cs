using Adapter.AcmePay;
using Adapter.Tests.Naive;
using Adapter.ZetaPay;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Adapter.Tests;

public class ProofTests
{
    private const string OrderId = "ORD-1001";
    private const decimal Amount = 49.99m;
    private const string Currency = "EUR";

    // The same amount in AcmePay's unit, worked out by hand: 49.99 EUR is 4999 cents.
    private const long AmountInCents = 4999;

    [Fact]
    public void Without_adapter_checkout_depends_on_AcmePay_types()
    {
        // Business code asks for AcmePay's client itself, so ZetaPay cannot be passed in
        // without editing NaiveCheckoutService.
        var dependency = typeof(NaiveCheckoutService).GetConstructors().Single().GetParameters().Single();
        Assert.Equal(typeof(AcmePayClient), dependency.ParameterType);

        // A charge works, but only through AcmePay.
        var acmePay = new AcmePayClient();
        var result = new NaiveCheckoutService(acmePay).Pay(OrderId, Amount, Currency);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(acmePay.Charges);
        Assert.Equal(AmountInCents, charge.AmountInCents);
    }

    [Fact]
    public void With_adapter_switching_provider_is_a_one_line_DI_change()
    {
        // Business code asks only for our own interface; it has no way to name a vendor.
        var dependency = typeof(CheckoutService).GetConstructors().Single().GetParameters().Single();
        Assert.Equal(typeof(IPaymentGateway), dependency.ParameterType);

        // Two apps that differ in one line: which adapter is the IPaymentGateway.
        using var withAcmePay = BuildCheckout(services => services.AddSingleton<IPaymentGateway, AcmePayGateway>());
        using var withZetaPay = BuildCheckout(services => services.AddSingleton<IPaymentGateway, ZetaPayGateway>());

        // The same CheckoutService call in both.
        Assert.True(withAcmePay.GetRequiredService<CheckoutService>().Pay(OrderId, Amount, Currency).Succeeded);
        Assert.True(withZetaPay.GetRequiredService<CheckoutService>().Pay(OrderId, Amount, Currency).Succeeded);

        // Each provider received the charge in its own shape, with the right amount.
        var acmeCharge = Assert.Single(withAcmePay.GetRequiredService<AcmePayClient>().Charges);
        Assert.Equal(AmountInCents, acmeCharge.AmountInCents);

        var zetaPayment = Assert.Single(withZetaPay.GetRequiredService<ZetaPayApi>().Payments);
        Assert.Equal(Amount, zetaPayment.Amount);
    }

    // Everything both apps share. Only the gateway registration is passed in, so it is the one line that differs.
    private static ServiceProvider BuildCheckout(Action<IServiceCollection> registerGateway)
    {
        var services = new ServiceCollection()
            .AddSingleton<AcmePayClient>()
            .AddSingleton<ZetaPayApi>()
            .AddTransient<CheckoutService>();
        registerGateway(services);
        return services.BuildServiceProvider();
    }
}
