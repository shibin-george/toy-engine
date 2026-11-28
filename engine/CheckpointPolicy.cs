namespace LiveEngine;

/// <summary>
/// Decides when the engine writes an instance to disk. Writing after every step makes long
/// processes slow, so the instance is written every few steps, and always before a task that is
/// not safe to run twice.
/// </summary>
public sealed class CheckpointPolicy(int interval = 5)
{
    private int _stepsSinceSave;

    /// <summary>A task that is not idempotent never starts from a stale save.</summary>
    public bool SaveBefore(Node node) => node is { Kind: NodeKind.Task, Idempotent: false };

    public bool SaveAfter(InstanceState state) => ++_stepsSinceSave >= interval || state.Frames.Count == 0;

    public void Saved() => _stepsSinceSave = 0;
}
