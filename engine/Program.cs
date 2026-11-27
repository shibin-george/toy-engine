using LiveEngine;

// Usage (from this folder):
//   dotnet run -- run refund <instanceId> order=A17 days=10 [--crash-before=<elementId>]
//   dotnet run -- resume <instanceId>
//
// Instances are saved as data/<instanceId>.json.
// --crash-before=<elementId> stops the process when it is about to run that element.

var store = new InstanceStore(Directory.CreateDirectory("data").FullName);
var options = args.Skip(3)
    .Select(a => a.Split('=', 2))
    .Where(pair => pair.Length == 2)
    .ToDictionary(pair => pair[0], pair => pair[1]);
options.Remove("--crash-before", out var crashBefore);

var engine = new Engine(Samples.Definitions, store, new TaskRunner(Samples.Handlers))
{
    CrashBefore = crashBefore,
};

try
{
    var state = args switch
    {
        ["run", var process, var instanceId, ..] => await engine.StartAsync(process, instanceId, options),
        ["resume", var instanceId] => await engine.ResumeAsync(instanceId),
        _ => null,
    };

    if (state is null)
    {
        Console.Error.WriteLine("Usage: run <process> <instanceId> [name=value ...] | resume <instanceId>");
        return 1;
    }

    Console.WriteLine($"{state.Status}: {string.Join(", ", state.Variables.Select(v => $"{v.Key}={v.Value}"))}");
    return 0;
}
catch (SimulatedCrashException)
{
    Console.WriteLine("-- process crashed (simulated) --");
    return 2;
}
