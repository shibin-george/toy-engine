using LiveEngine.Steps;

namespace LiveEngine;

/// <summary>Test hook: stands in for the process dying.</summary>
public sealed class SimulatedCrashException() : Exception("Simulated crash.");

/// <summary>
/// Runs an instance one step at a time and saves it at the checkpoints that
/// <see cref="CheckpointPolicy"/> picks. If the process dies,
/// <see cref="ResumeAsync"/> continues from the last saved state.
///
/// The promise to process authors: a step that finished and was saved never runs again. Only the
/// step that was running when the process died can run a second time.
/// </summary>
public sealed class Engine(
    IReadOnlyDictionary<string, ProcessDefinition> definitions,
    InstanceStore store,
    IEnumerable<IStep> steps,
    CheckpointPolicy checkpoints
)
{
    private readonly Dictionary<NodeKind, IStep> _steps = steps.ToDictionary(s => s.Kind);

    /// <summary>Test hook: the process "dies" when it is about to run this element.</summary>
    public string? CrashBefore { get; init; }

    public Task<InstanceState> StartAsync(string process, string instanceId, Dictionary<string, string> variables)
    {
        var root = definitions[process].Scope(ProcessDefinition.Root);
        var state = new InstanceState
        {
            Id = instanceId,
            Process = process,
            Frames = [new Frame { Scope = root.Id, Position = root.Start.Id }],
            Variables = variables,
        };
        store.Save(state);
        return RunAsync(state);
    }

    public Task<InstanceState> ResumeAsync(string instanceId) => RunAsync(store.Load(instanceId));

    private async Task<InstanceState> RunAsync(InstanceState state)
    {
        var definition = definitions[state.Process];
        while (state.Frames is [.., var frame])
        {
            var node = definition.Scope(frame.Scope).Node(frame.Position);
            if (node.Id == CrashBefore)
            {
                throw new SimulatedCrashException();
            }

            state.Status = "Running";
            if (checkpoints.SaveBefore(node))
            {
                Save(state);
            }

            try
            {
                await _steps[node.Kind].ExecuteAsync(new StepContext(definition, state, frame, node));
            }
            catch (Exception e)
            {
                // The instance stays on this step. An operator decides whether to resume it.
                state.Status = "Faulted";
                state.Variables["error"] = e.Message;
                Save(state);
                return state;
            }

            if (state.Frames.Count == 0)
            {
                state.Status = "Completed";
            }

            if (checkpoints.SaveAfter(state))
            {
                Save(state);
            }
        }

        return state;
    }

    private void Save(InstanceState state)
    {
        store.Save(state);
        checkpoints.Saved();
    }
}
