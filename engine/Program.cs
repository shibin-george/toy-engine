using LiveEngine;
using LiveEngine.Handlers;

// Usage (from this folder):
//   dotnet run -- run refund <instanceId> order=A17 days=10 items=shirt,mug [--crash-before=<elementId>]
//   dotnet run -- resume <instanceId>
//   dotnet run -- list
//
// Instances are saved as data/<instanceId>.json.
// --crash-before=<elementId> stops the process when it is about to run that element.

var store = new InstanceStore(Directory.CreateDirectory("data").FullName);
var options = args.Skip(3)
    .Select(a => a.Split('=', 2))
    .Where(pair => pair.Length == 2)
    .ToDictionary(pair => pair[0], pair => pair[1]);
options.Remove("--crash-before", out var crashBefore);

var tasks = new TaskRunner(new RetryPolicy());
RefundHandlers.Register(tasks);
var engine = EngineBuilder.Build(store, tasks, crashBefore);

try
{
    switch (args)
    {
        case ["run", var process, var instanceId, ..]:
            Print(await engine.StartAsync(process, instanceId, options));
            return 0;
        case ["resume", var instanceId]:
            Print(await engine.ResumeAsync(instanceId));
            return 0;
        case ["list"]:
            foreach (var state in store.LoadAll())
            {
                var position = string.Join(" > ", state.Frames.Select(f => f.Position));
                Console.WriteLine($"{state.Id}\t{state.Status}\t{position}");
            }

            return 0;
        default:
            Console.Error.WriteLine("Usage: run <process> <instanceId> [name=value ...] | resume <instanceId> | list");
            return 1;
    }
}
catch (SimulatedCrashException)
{
    Console.WriteLine("-- process crashed (simulated) --");
    return 2;
}

static void Print(InstanceState state) =>
    Console.WriteLine($"{state.Status}: {string.Join(", ", state.Variables.Select(v => $"{v.Key}={v.Value}"))}");
