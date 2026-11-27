namespace LiveEngine;

public enum NodeKind
{
    Start,
    Task,
    Gateway,
    End,
}

/// <summary>
/// An outgoing flow. <see cref="Condition"/> is read only on gateways and has the form
/// <c>variable == value</c>; null marks the default flow.
/// </summary>
public sealed record Edge(string Target, string? Condition = null);

public sealed record Node(string Id, NodeKind Kind)
{
    public IReadOnlyList<Edge> Outgoing { get; init; } = [];

    /// <summary>Task only: the name of the handler that does the work.</summary>
    public string? Handler { get; init; }

    /// <summary>Task only: the variable whose value the handler receives.</summary>
    public string? Input { get; init; }

    /// <summary>Task only: the variable that receives the handler's result.</summary>
    public string? Output { get; init; }

    /// <summary>Task only: true when running the handler twice has the same effect as running it once.</summary>
    public bool Idempotent { get; init; }
}

public sealed class ProcessDefinition(string name, params Node[] nodes)
{
    public string Name { get; } = name;

    public IReadOnlyDictionary<string, Node> Nodes { get; } = nodes.ToDictionary(n => n.Id);

    public Node Start { get; } = nodes.Single(n => n.Kind == NodeKind.Start);
}

/// <summary>Everything the engine knows about one instance. It is saved as one JSON file.</summary>
public sealed class InstanceState
{
    public required string Id { get; init; }

    public required string Process { get; init; }

    /// <summary>The element to run next, or null when the instance has ended.</summary>
    public string? Position { get; set; }

    public string Status { get; set; } = "Running";

    public Dictionary<string, string> Variables { get; init; } = [];
}
