using LiveEngine;
using Xunit;

namespace LiveEngine.Tests;

/// <summary>Runs the <c>refund</c> process with handlers that record what they did.</summary>
public sealed class EngineTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("engine-tests").FullName;
    private readonly List<string> _effects = [];
    private int _policyTimeouts;
    private int _paymentTimeouts;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task ApprovedRefund_RunsEveryStepOnce()
    {
        var state = await Build().StartAsync("refund", "r-1", Variables(days: 10));

        Assert.Equal("Completed", state.Status);
        Assert.Equal(["restock shirt", "restock mug", "pay A17", "email Your refund for order A17 is paid."], _effects);
    }

    [Fact]
    public async Task LateRefund_IsRejected()
    {
        var state = await Build().StartAsync("refund", "r-2", Variables(days: 45));

        Assert.Equal("Completed", state.Status);
        Assert.Equal(["email Order A17 is outside the 30-day refund window."], _effects);
    }

    [Fact]
    public async Task Resume_AfterCrash_DoesNotRepeatFinishedSteps()
    {
        await Assert.ThrowsAsync<SimulatedCrashException>(() =>
            Build(crashBefore: "notify_customer").StartAsync("refund", "r-3", Variables(days: 10))
        );

        var state = await Build().ResumeAsync("r-3");

        Assert.Equal("Completed", state.Status);
        Assert.Equal(2, _effects.Count(e => e.StartsWith("restock")));
        Assert.Equal(1, _effects.Count(e => e.StartsWith("pay")));
    }

    [Fact]
    public async Task IdempotentTask_ThatTimesOut_IsRetried()
    {
        _policyTimeouts = 2;

        var state = await Build().StartAsync("refund", "r-4", Variables(days: 10));

        Assert.Equal("Completed", state.Status);
    }

    [Fact]
    public async Task NonIdempotentTask_ThatTimesOut_IsNotRetried()
    {
        _paymentTimeouts = 1;

        var state = await Build().StartAsync("refund", "r-5", Variables(days: 10));

        Assert.Equal("Faulted", state.Status);
        Assert.Equal(1, _effects.Count(e => e.StartsWith("pay")));
    }

    private static Dictionary<string, string> Variables(int days) =>
        new()
        {
            ["order"] = "A17",
            ["days"] = days.ToString(),
            ["items"] = "shirt,mug",
        };

    private Engine Build(string? crashBefore = null)
    {
        var tasks = new TaskRunner(new RetryPolicy());
        tasks.Register(
            "policy.check",
            c =>
                _policyTimeouts-- > 0
                    ? throw new TimeoutException("The policy service timed out.")
                    : Task.FromResult(int.Parse(c.Input) <= 30 ? "approve" : "reject")
        );
        tasks.Register("stock.return", c => Record($"restock {c.Input}"));
        tasks.Register(
            "payments.refund",
            async c =>
            {
                // The provider can time out after the money moved.
                await Record($"pay {c.Input}");
                return _paymentTimeouts-- > 0 ? throw new TimeoutException("The payment provider timed out.") : "paid";
            }
        );
        tasks.Register("email.send", c => Record($"email {c.Input}"));
        return EngineBuilder.Build(new InstanceStore(_directory), tasks, crashBefore);
    }

    private Task<string> Record(string effect)
    {
        _effects.Add(effect);
        return Task.FromResult("done");
    }
}
