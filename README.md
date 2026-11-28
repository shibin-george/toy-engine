# Mini workflow engine

A small workflow engine used for an interview exercise. It runs a process one step at a time and
saves the instance to disk, so that an instance can continue after the process stops.

## Requirements

- .NET 10 SDK

## Run it

From the `engine` folder:

```bash
dotnet run -- run refund r-1 order=A17 days=10 items=shirt,mug
```

```bash
dotnet run -- resume r-1
```

```bash
dotnet run -- list
```

- Instances are saved as `engine/data/<instanceId>.json`.
- Add `--crash-before=<elementId>` to `run` to stop the process when it is about to run that element.
- Process definitions are JSON files in `engine/processes`.

## Test it

From the `tests` folder:

```bash
dotnet test
```

## Layout

| Path | Contents |
|---|---|
| `engine/Model.cs` | Process definition, frames and instance state |
| `engine/Definitions/ProcessLoader.cs` | Reads and validates the JSON process definitions |
| `engine/Expressions.cs` | Flow conditions and `${variable}` templates |
| `engine/Engine.cs` | The loop that runs an instance |
| `engine/Steps/Steps.cs` | One step class per element kind |
| `engine/TaskRunner.cs`, `engine/RetryPolicy.cs` | Runs task handlers and decides on retries |
| `engine/InstanceStore.cs` | Saves and loads instances |
| `engine/Handlers/RefundHandlers.cs` | The task handlers of the sample process |
| `engine/processes/refund.json` | The `refund` sample process |
| `engine/Program.cs` | Command line |
| `tests/` | xUnit tests |
