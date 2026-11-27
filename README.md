# Mini workflow engine

A small workflow engine used for an interview exercise. It runs a process one step at a time and
saves the instance to disk, so that an instance can continue after the process stops.

## Requirements

- .NET 10 SDK

## Run it

From the `engine` folder:

```bash
dotnet run -- run refund r-1 order=A17 days=10
```

```bash
dotnet run -- resume r-1
```

- Instances are saved as `engine/data/<instanceId>.json`.
- Add `--crash-before=<elementId>` to `run` to stop the process when it is about to run that element.
- The sample process and its task handlers are in `engine/Samples.cs`.

## Layout

| File | Contents |
|---|---|
| `engine/Model.cs` | Process definition and instance state |
| `engine/Engine.cs` | The loop that runs an instance |
| `engine/TaskRunner.cs` | Runs task handlers |
| `engine/InstanceStore.cs` | Saves and loads instances |
| `engine/Samples.cs` | The `refund` sample process |
| `engine/Program.cs` | Command line |
