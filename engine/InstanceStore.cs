using System.Text.Json;

namespace LiveEngine;

/// <summary>Saves each instance as <c>&lt;directory&gt;/&lt;instanceId&gt;.json</c>.</summary>
public sealed class InstanceStore(string directory)
{
    private readonly object _saveLock = new();

    public void Save(InstanceState state)
    {
        var path = PathOf(state.Id);
        lock (_saveLock)
        {
            // Write to a temporary file and rename it, so a reader never sees a half-written instance.
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(state));
            File.Move(path + ".tmp", path, overwrite: true);
        }
    }

    public InstanceState Load(string instanceId) =>
        JsonSerializer.Deserialize<InstanceState>(File.ReadAllText(PathOf(instanceId)))
        ?? throw new InvalidDataException($"Instance '{instanceId}' is corrupt.");

    public IEnumerable<InstanceState> LoadAll() =>
        Directory.GetFiles(directory, "*.json").Select(Path.GetFileNameWithoutExtension).Order().Select(id => Load(id ?? ""));

    private string PathOf(string instanceId) => Path.Combine(directory, instanceId + ".json");
}
