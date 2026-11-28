namespace LiveEngine.Steps;

/// <summary>What a step works on: the active frame of an instance and the element it is on.</summary>
public sealed record StepContext(ProcessDefinition Definition, InstanceState State, Frame Frame, Node Node)
{
    /// <summary>Moves the frame along the first flow whose condition is true, or the default flow.</summary>
    public void Advance()
    {
        var flow =
            Node.Outgoing.FirstOrDefault(e => e.Condition is not null && Expressions.IsTrue(e.Condition, State.Variables))
            ?? Node.Outgoing.FirstOrDefault(e => e.Condition is null)
            ?? throw new InvalidOperationException($"No flow of '{Node.Id}' can be taken.");
        Frame.Position = flow.Target;
    }
}

/// <summary>Runs one kind of element. A step changes the instance in memory; the engine saves it.</summary>
public interface IStep
{
    NodeKind Kind { get; }

    Task ExecuteAsync(StepContext context);
}

public sealed class StartStep : IStep
{
    public NodeKind Kind => NodeKind.Start;

    public Task ExecuteAsync(StepContext context)
    {
        context.Advance();
        return Task.CompletedTask;
    }
}

public sealed class GatewayStep : IStep
{
    public NodeKind Kind => NodeKind.Gateway;

    public Task ExecuteAsync(StepContext context)
    {
        context.Advance();
        return Task.CompletedTask;
    }
}

public sealed class TaskStep(TaskRunner tasks) : IStep
{
    public NodeKind Kind => NodeKind.Task;

    public async Task ExecuteAsync(StepContext context)
    {
        var (_, state, _, node) = context;
        var input = Expressions.Render(node.Input, state.Variables);
        var result = await tasks.RunAsync(node, new TaskContext(state.Id, node.Id, input));
        if (node.Output is not null)
        {
            state.Variables[node.Output] = result;
        }

        context.Advance();
    }
}

/// <summary>
/// Runs the body once per item, one item after the other. Each visit of this element either
/// opens a frame for the next item, or leaves the loop when every item is finished.
/// </summary>
public sealed class ForEachStep : IStep
{
    public NodeKind Kind => NodeKind.ForEach;

    public Task ExecuteAsync(StepContext context)
    {
        var (definition, state, frame, node) = context;
        var items = state
            .Variables.GetValueOrDefault(node.Collection ?? "", "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (frame.Iteration < items.Length)
        {
            state.Variables[node.Item ?? "item"] = items[frame.Iteration];
            state.Frames.Add(new Frame { Scope = node.Id, Position = definition.Scope(node.Id).Start.Id });
        }
        else
        {
            frame.Iteration = 0;
            context.Advance();
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Closes the active frame. The end of a for-each body counts one finished item on the frame
/// that holds the for-each element. The end of the root scope leaves the instance without frames.
/// </summary>
public sealed class EndStep : IStep
{
    public NodeKind Kind => NodeKind.End;

    public Task ExecuteAsync(StepContext context)
    {
        var frames = context.State.Frames;
        frames.RemoveAt(frames.Count - 1);
        if (frames is [.., var parent])
        {
            parent.Iteration++;
        }

        return Task.CompletedTask;
    }
}
