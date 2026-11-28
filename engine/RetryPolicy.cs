namespace LiveEngine;

/// <summary>Decides whether a failed task attempt gets another attempt.</summary>
public sealed class RetryPolicy(int maxAttempts = 3)
{
    // A timeout does not tell us whether the handler did its work before it failed, so only a
    // task that is declared idempotent gets another attempt.
    public bool ShouldRetry(Node node, Exception error, int attempt) =>
        node.Idempotent && error is TimeoutException && attempt < maxAttempts;

    public TimeSpan DelayAfter(int attempt) => TimeSpan.FromMilliseconds(50 * attempt);
}
