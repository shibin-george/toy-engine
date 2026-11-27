namespace LiveEngine;

public sealed record TaskContext(string InstanceId, string NodeId, string Input);

public delegate Task<string> TaskHandler(TaskContext context);

public sealed class TaskRunner(IReadOnlyDictionary<string, TaskHandler> handlers)
{
    private const int MaxAttempts = 3;

    public async Task<string> RunAsync(Node node, InstanceState state)
    {
        if (node.Handler is null || !handlers.TryGetValue(node.Handler, out var handler))
        {
            throw new InvalidOperationException($"Task '{node.Id}' has no registered handler.");
        }

        var input = node.Input is null ? "" : state.Variables.GetValueOrDefault(node.Input, "");
        var context = new TaskContext(state.Id, node.Id, input);

        // A timeout does not tell us whether the handler did its work before it failed, so only a
        // handler that is declared idempotent gets another attempt.
        var attempts = node.Idempotent ? MaxAttempts : 1;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await handler(context);
            }
            catch (TimeoutException) when (attempt < attempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt));
            }
        }
    }
}
