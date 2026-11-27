namespace LiveEngine;

/// <summary>Test hook: stands in for the process dying.</summary>
public sealed class SimulatedCrashException() : Exception("Simulated crash.");

/// <summary>
/// Runs an instance one step at a time and saves it after every step. If the process dies,
/// <see cref="ResumeAsync"/> continues from the last saved position.
///
/// The promise to process authors: a step that finished and was saved never runs again. Only the
/// step that was running when the process died can run a second time.
/// </summary>
public sealed class Engine(
    IReadOnlyDictionary<string, ProcessDefinition> definitions,
    InstanceStore store,
    TaskRunner tasks
)
{
    /// <summary>Test hook: the process "dies" when it is about to run this element.</summary>
    public string? CrashBefore { get; init; }

    public Task<InstanceState> StartAsync(string process, string instanceId, Dictionary<string, string> variables)
    {
        var state = new InstanceState
        {
            Id = instanceId,
            Process = process,
            Position = definitions[process].Start.Id,
            Variables = variables,
        };
        store.Save(state);
        return RunAsync(state);
    }

    public Task<InstanceState> ResumeAsync(string instanceId) => RunAsync(store.Load(instanceId));

    private async Task<InstanceState> RunAsync(InstanceState state)
    {
        var definition = definitions[state.Process];
        while (state.Position is not null)
        {
            var node = definition.Nodes[state.Position];
            if (node.Id == CrashBefore)
            {
                throw new SimulatedCrashException();
            }

            state.Status = "Running";
            if (node.Kind == NodeKind.Task)
            {
                try
                {
                    var result = await tasks.RunAsync(node, state);
                    if (node.Output is not null)
                    {
                        state.Variables[node.Output] = result;
                    }
                }
                catch (Exception e)
                {
                    // The instance stays on this step. An operator decides whether to resume it.
                    state.Status = "Faulted";
                    state.Variables["error"] = e.Message;
                    store.Save(state);
                    return state;
                }
            }

            state.Position = Next(node, state);
            if (state.Position is null)
            {
                state.Status = "Completed";
            }

            store.Save(state);
        }

        return state;
    }

    private static string? Next(Node node, InstanceState state) =>
        node.Kind switch
        {
            NodeKind.End => null,
            NodeKind.Gateway => (
                node.Outgoing.FirstOrDefault(e => e.Condition is not null && IsTrue(e.Condition, state))
                ?? node.Outgoing.First(e => e.Condition is null)
            ).Target,
            _ => node.Outgoing[0].Target,
        };

    /// <summary>Evaluates <c>variable == value</c>.</summary>
    private static bool IsTrue(string condition, InstanceState state)
    {
        var parts = condition.Split(" == ", 2);
        return parts.Length == 2
            ? state.Variables.GetValueOrDefault(parts[0], "") == parts[1]
            : throw new FormatException($"Cannot parse condition '{condition}'.");
    }
}
