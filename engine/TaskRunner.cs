namespace LiveEngine;

public sealed record TaskContext(string InstanceId, string NodeId, string Input);

public delegate Task<string> TaskHandler(TaskContext context);

/// <summary>Finds the handler of a task and runs it under the retry policy.</summary>
public sealed class TaskRunner(RetryPolicy retries)
{
    private readonly Dictionary<string, TaskHandler> _handlers = [];

    public void Register(string name, TaskHandler handler) => _handlers[name] = handler;

    public async Task<string> RunAsync(Node node, TaskContext context)
    {
        if (!_handlers.TryGetValue(node.Handler ?? "", out var handler))
        {
            throw new InvalidOperationException($"No handler '{node.Handler}' is registered for '{node.Id}'.");
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await handler(context);
            }
            catch (Exception error) when (retries.ShouldRetry(node, error, attempt))
            {
                await Task.Delay(retries.DelayAfter(attempt));
            }
        }
    }
}
