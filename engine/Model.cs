namespace LiveEngine;

public enum NodeKind
{
    Start,
    Task,
    Gateway,
    ForEach,
    End,
}

/// <summary>A flow to the next element. A flow without a condition is the default flow.</summary>
public sealed record Edge(string Target, string? Condition = null);

public sealed record Node(string Id, NodeKind Kind)
{
    public IReadOnlyList<Edge> Outgoing { get; init; } = [];

    /// <summary>Task: the name of the registered handler.</summary>
    public string? Handler { get; init; }

    /// <summary>Task: the handler input. <c>${name}</c> is replaced with the variable's value.</summary>
    public string? Input { get; init; }

    /// <summary>Task: the variable that receives the handler result.</summary>
    public string? Output { get; init; }

    /// <summary>Task: true when running the handler twice has the same effect as running it once.</summary>
    public bool Idempotent { get; init; }

    /// <summary>ForEach: the variable that holds the comma-separated items.</summary>
    public string? Collection { get; init; }

    /// <summary>ForEach: the variable that receives the current item.</summary>
    public string? Item { get; init; }
}

/// <summary>
/// A list of elements with exactly one start: the process itself (<see cref="ProcessDefinition.Root"/>),
/// or the body of a for-each element. The scope of a body has the id of its for-each element.
/// </summary>
public sealed class Scope(string id, IEnumerable<Node> nodes)
{
    private readonly Dictionary<string, Node> _nodes = nodes.ToDictionary(n => n.Id);

    public string Id => id;

    public Node Start => _nodes.Values.Single(n => n.Kind == NodeKind.Start);

    public Node Node(string nodeId) =>
        _nodes.TryGetValue(nodeId, out var node)
            ? node
            : throw new KeyNotFoundException($"Scope '{id}' has no element '{nodeId}'.");
}

public sealed class ProcessDefinition(string name, IEnumerable<Scope> scopes)
{
    public const string Root = "root";

    private readonly Dictionary<string, Scope> _scopes = scopes.ToDictionary(s => s.Id);

    public string Name => name;

    public Scope Scope(string scopeId) =>
        _scopes.TryGetValue(scopeId, out var scope)
            ? scope
            : throw new KeyNotFoundException($"Process '{name}' has no scope '{scopeId}'.");
}

/// <summary>Where an instance is inside one scope. The last frame of an instance is the active one.</summary>
public sealed class Frame
{
    public required string Scope { get; set; }

    public required string Position { get; set; }

    /// <summary>While the frame is on a for-each element: how many items are finished.</summary>
    public int Iteration { get; set; }
}

/// <summary>Everything that is saved for an instance.</summary>
public sealed class InstanceState
{
    public required string Id { get; set; }

    public required string Process { get; set; }

    /// <summary>Running, Completed or Faulted.</summary>
    public string Status { get; set; } = "Running";

    public List<Frame> Frames { get; set; } = [];

    public Dictionary<string, string> Variables { get; set; } = [];
}
