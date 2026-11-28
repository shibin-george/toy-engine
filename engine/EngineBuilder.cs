using LiveEngine.Definitions;
using LiveEngine.Steps;

namespace LiveEngine;

/// <summary>Wires an engine: the process definitions next to the executable, and one step per element kind.</summary>
public static class EngineBuilder
{
    public static Engine Build(InstanceStore store, TaskRunner tasks, string? crashBefore = null)
    {
        var definitions = ProcessLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "processes"));
        IStep[] steps = [new StartStep(), new TaskStep(tasks), new GatewayStep(), new ForEachStep(), new EndStep()];
        return new Engine(definitions, store, steps, new CheckpointPolicy()) { CrashBefore = crashBefore };
    }
}
