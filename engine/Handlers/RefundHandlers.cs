namespace LiveEngine.Handlers;

/// <summary>The task handlers of the <c>refund</c> process. They print what they do.</summary>
public static class RefundHandlers
{
    private static int _paymentCalls;

    public static void Register(TaskRunner tasks)
    {
        tasks.Register(
            "policy.check",
            c => Done(c, $"checked the policy for {c.Input} days", int.Parse(c.Input) <= 30 ? "approve" : "reject")
        );
        tasks.Register("stock.return", c => Done(c, $"RESTOCKED one {c.Input}", "restocked"));
        tasks.Register("payments.refund", PayRefundAsync);
        tasks.Register("email.send", c => Done(c, $"EMAILED: {c.Input}", "sent"));
    }

    /// <summary>
    /// The payment provider takes no idempotency key, and it can time out after the money moved.
    /// Set FLAKY_PAYMENTS=1 to make the first call do exactly that.
    /// </summary>
    private static Task<string> PayRefundAsync(TaskContext context)
    {
        Console.WriteLine($"  [{context.NodeId}] PAID the refund for order {context.Input}");
        if (
            Environment.GetEnvironmentVariable("FLAKY_PAYMENTS") == "1"
            && Interlocked.Increment(ref _paymentCalls) == 1
        )
        {
            throw new TimeoutException("Payment provider timed out.");
        }

        return Task.FromResult("paid");
    }

    private static Task<string> Done(TaskContext context, string message, string result)
    {
        Console.WriteLine($"  [{context.NodeId}] {message}");
        return Task.FromResult(result);
    }
}
