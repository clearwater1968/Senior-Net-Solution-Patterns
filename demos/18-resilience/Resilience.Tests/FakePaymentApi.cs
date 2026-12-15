using System.Net;

namespace Resilience.Tests;

// Stands in for the external Payment API. It answers with a scripted status per call, so a test
// chooses exactly which calls fail. It sits below the resilience handler, so every retry reaches it.
public class FakePaymentApi(HttpStatusCode fallback, params HttpStatusCode[] script) : HttpMessageHandler
{
    private readonly Queue<HttpStatusCode> _script = new(script);

    public int Calls { get; private set; }

    public List<string?> IdempotencyKeys { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        IdempotencyKeys.Add(request.Headers.TryGetValues("Idempotency-Key", out var keys) ? keys.Single() : null);
        var status = _script.TryDequeue(out var scripted) ? scripted : fallback;
        return Task.FromResult(new HttpResponseMessage(status));
    }
}
