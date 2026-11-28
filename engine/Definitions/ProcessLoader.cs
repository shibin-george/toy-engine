using System.Text.Json;

namespace LiveEngine.Definitions;

/// <summary>Reads process definitions from JSON files and rejects definitions that cannot run.</summary>
public static class ProcessLoader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static IReadOnlyDictionary<string, ProcessDefinition> LoadAll(string directory) =>
        Directory.GetFiles(directory, "*.json").Select(f => Parse(File.ReadAllText(f))).ToDictionary(d => d.Name);

    public static ProcessDefinition Parse(string json)
    {
        var process =
            JsonSerializer.Deserialize<ProcessDto>(json, Options)
            ?? throw new InvalidDataException("The process definition is empty.");

        var scopes = new List<Scope>();
        AddScope(ProcessDefinition.Root, process.Nodes ?? [], scopes);
        return new ProcessDefinition(process.Name ?? throw new InvalidDataException("The process has no name."), scopes);
    }

    private static void AddScope(string scopeId, List<NodeDto> elements, List<Scope> scopes)
    {
        var nodes = elements.Select(ToNode).ToList();
        Validate(scopeId, nodes);
        if (scopes.Any(s => s.Id == scopeId))
        {
            throw new InvalidDataException($"The id '{scopeId}' is used by more than one for-each element.");
        }

        scopes.Add(new Scope(scopeId, nodes));
        foreach (var element in elements)
        {
            if (ToKind(element) == NodeKind.ForEach)
            {
                AddScope(element.Id, element.Body ?? [], scopes);
            }
        }
    }

    private static Node ToNode(NodeDto element) =>
        new(element.Id ?? throw new InvalidDataException("An element has no id."), ToKind(element))
        {
            Outgoing = ToEdges(element),
            Handler = element.Handler,
            Input = element.Input,
            Output = element.Output,
            Idempotent = element.Idempotent,
            Collection = element.Collection,
            Item = element.Item,
        };

    private static NodeKind ToKind(NodeDto element) =>
        Enum.TryParse<NodeKind>(element.Kind, ignoreCase: true, out var kind)
            ? kind
            : throw new InvalidDataException($"Element '{element.Id}' has the unknown kind '{element.Kind}'.");

    /// <summary>An element has either one <c>next</c> or a list of <c>flows</c>.</summary>
    private static List<Edge> ToEdges(NodeDto element)
    {
        if (element.Flows is { } flows)
        {
            return flows.Select(f => new Edge(f.To, f.When)).ToList();
        }

        return element.Next is { } next ? [new Edge(next)] : [];
    }

    private static void Validate(string scopeId, List<Node> nodes)
    {
        if (nodes.Count(n => n.Kind == NodeKind.Start) != 1)
        {
            throw new InvalidDataException($"Scope '{scopeId}' must have exactly one start element.");
        }

        var ids = nodes.Select(n => n.Id).ToHashSet();
        if (ids.Count != nodes.Count)
        {
            throw new InvalidDataException($"Scope '{scopeId}' has two elements with the same id.");
        }

        foreach (var node in nodes)
        {
            var problem = node switch
            {
                { Kind: NodeKind.End, Outgoing.Count: > 0 } => "is an end element with an outgoing flow",
                { Kind: not NodeKind.End, Outgoing.Count: 0 } => "has no outgoing flow",
                { Kind: NodeKind.Task, Handler: null } => "is a task without a handler",
                { Kind: NodeKind.ForEach, Collection: null } => "is a for-each without a collection",
                { Kind: NodeKind.ForEach, Item: null } => "is a for-each without an item variable",
                _ => node.Outgoing.FirstOrDefault(e => !ids.Contains(e.Target)) is { } broken
                    ? $"has a flow to the unknown element '{broken.Target}'"
                    : null,
            };

            if (problem is not null)
            {
                throw new InvalidDataException($"Element '{node.Id}' {problem}.");
            }
        }
    }

    private sealed record ProcessDto(string? Name, List<NodeDto>? Nodes);

    private sealed record FlowDto(string To, string? When);

    private sealed record NodeDto(
        string Id,
        string Kind,
        string? Next,
        List<FlowDto>? Flows,
        string? Handler,
        string? Input,
        string? Output,
        bool Idempotent,
        string? Collection,
        string? Item,
        List<NodeDto>? Body
    );
}
