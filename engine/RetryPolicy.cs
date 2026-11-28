namespace LiveEngine;

/// <summary>Decides whether a failed task attempt gets another attempt.</summary>
public sealed class RetryPolicy(int maxAttempts = 3)
{
    // A timeout is transient. Every task gets another attempt, so that one slow dependency does
    // not leave the instance faulted for an operator to resume by hand.
    public bool ShouldRetry(Node node, Exception error, int attempt) =>
        error is TimeoutException && attempt < maxAttempts;

    public TimeSpan DelayAfter(int attempt) => TimeSpan.FromMilliseconds(50 * attempt);
}
