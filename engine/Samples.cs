namespace LiveEngine;

public static class Samples
{
    private static int _paymentCalls;

    public static IReadOnlyDictionary<string, ProcessDefinition> Definitions { get; } =
        new[] { Refund() }.ToDictionary(d => d.Name);

    public static IReadOnlyDictionary<string, TaskHandler> Handlers { get; } =
        new Dictionary<string, TaskHandler>
        {
            ["check_policy"] = c =>
                Done(c, $"checked the policy for {c.Input} days", int.Parse(c.Input) <= 30 ? "approve" : "reject"),
            ["pay_refund"] = PayRefundAsync,
            ["notify_customer"] = c => Done(c, "told the customer the refund is paid", "sent"),
            ["send_rejection"] = c => Done(c, "sent the rejection letter", "sent"),
        };

    /// <summary>Refund an order when it is inside the 30-day window. Variables: order, days.</summary>
    private static ProcessDefinition Refund() =>
        new(
            "refund",
            new Node("start", NodeKind.Start) { Outgoing = [new("check_policy")] },
            new Node("check_policy", NodeKind.Task)
            {
                Handler = "check_policy",
                Input = "days",
                Output = "decision",
                Idempotent = true,
                Outgoing = [new("approved")],
            },
            new Node("approved", NodeKind.Gateway)
            {
                Outgoing = [new("pay_refund", "decision == approve"), new("send_rejection")],
            },
            new Node("pay_refund", NodeKind.Task)
            {
                Handler = "pay_refund",
                Input = "order",
                Output = "payment",
                Idempotent = false,
                Outgoing = [new("notify_customer")],
            },
            new Node("notify_customer", NodeKind.Task)
            {
                Handler = "notify_customer",
                Input = "order",
                Idempotent = true,
                Outgoing = [new("end")],
            },
            new Node("send_rejection", NodeKind.Task)
            {
                Handler = "send_rejection",
                Input = "order",
                Idempotent = true,
                Outgoing = [new("end")],
            },
            new Node("end", NodeKind.End)
        );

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
