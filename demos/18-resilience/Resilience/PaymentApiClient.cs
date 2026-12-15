using System.Net.Http.Json;

namespace Resilience;

// Typed HttpClient for the external Payment API. It knows the call, not the retries:
// those live in the handler that AddPaymentApiClient puts in front of it.
public class PaymentApiClient(HttpClient httpClient)
{
    public async Task Pay(Guid orderId, decimal amount)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "payments")
        {
            Content = JsonContent.Create(new { orderId, amount }),
        };
        // PATTERN: one key per payment, set once on the request, so every retry carries the same key.
        // The standard handler retries POST too, which is only safe because the API is idempotent (#17).
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());

        using var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
}
