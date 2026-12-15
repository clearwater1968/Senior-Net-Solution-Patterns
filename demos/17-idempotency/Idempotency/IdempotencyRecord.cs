namespace Idempotency;

// One row per Idempotency-Key a client has sent to POST /payments. Key is the primary key, so only one
// request can claim it. StatusCode and ResponseBody stay null while that request is still charging.
public sealed class IdempotencyRecord(string key, DateTimeOffset createdAt)
{
    public string Key { get; private set; } = key;

    public int? StatusCode { get; private set; }

    public string? ResponseBody { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;

    // Stores the response, so every later request with this key gets the same answer.
    public void Complete(int statusCode, string responseBody)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }
}
