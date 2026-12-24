using Maestra.Tests.Generated;
using Maestra.Tests.Sections;
using Microsoft.Extensions.Logging;
using static Maestra.Tests.Orchestration.FakeRouteTable;

namespace Maestra.Tests.Orchestration;

public class LoggingTests
{
    readonly ListLogger log = new();
    readonly ManualTime time = new();

    IEnumerable<(LogLevel, string)> Lines => log.Entries.Select(e => (e.Level, e.Message));

    Orchestrator Host(IRouteTable table, OrchestratorOptions? options = null) =>
        new(table, new FakeServices(typeof(ILoggerFactory), log), options ?? new OrchestratorOptions { Time = time });

    static FakeRouteTable Throwing(Exception error) => With("a", (Action<CueCall>)(_ => throw error));

    [Fact]
    public async Task Unexpected_failures_are_errors()
    {
        var error = new InvalidOperationException("kaboom");
        await Host(Throwing(error)).HandleAsync("""{"id":1,"route":"a"}""");
        Assert.Equal("Maestra.Orchestrator", log.Category);
        Assert.Equal((LogLevel.Error, "Cue 'a' failed with internal.", error), Assert.Single(log.Entries));
    }

    [Fact]
    public async Task Failures_with_a_code_are_warnings()
    {
        var error = new MaestraException("ReadOnlyError", "locked");
        await Host(Throwing(error)).HandleAsync("""{"id":1,"route":"a"}""");
        Assert.Equal((LogLevel.Warning, "Cue 'a' failed with ReadOnlyError.", error), Assert.Single(log.Entries));
    }

    [Theory]
    [InlineData("""{"id":1,"route":"nope"}""", "No cue matches route 'nope'.")]
    [InlineData("not json, secret", "Rejected a request: Malformed request.")]
    [InlineData("""{"id":1}""", "Rejected a request: Missing route.")]
    public async Task Requests_that_reach_no_cue_are_warnings(string request, string message)
    {
        await Host(FakeRouteTable.Empty).HandleAsync(request);
        Assert.Equal((LogLevel.Warning, message, null), Assert.Single(log.Entries));
    }

    [Fact]
    public async Task Too_large_messages_are_logged()
    {
        var host = Host(With("a", c => c.Data.WriteStringValue(new string('x', 200))), new OrchestratorOptions { MaxMessageBytes = 200 });
        await host.HandleAsync("""{"id":1,"route":"a"}""");
        await host.HandleAsync("{\"id\":1,\"route\":\"a\",\"payload\":\"" + new string('x', 200) + "\"}");
        Assert.Equal(
            [
                (LogLevel.Error, "The response from cue 'a' is too large.", null),
                (LogLevel.Warning, "Rejected a request: Message too large.", null),
            ],
            log.Entries);
    }

    [Fact]
    public async Task Rejected_payloads_are_logged_without_their_contents()
    {
        var size = CueRuntime.TypeInfo<Size>(StrictJson.Default, CueRuntime.JsonOptions(StrictJson.Default));
        var table = With("a", c => { CueRuntime.ReadPayload(c.Payload, size, "size", allowNull: false); });
        var response = await Host(table).HandleAsync("""{"id":1,"route":"a","payload":{"width":1,"secret":2}}""");
        Assert.Contains("secret", response);
        Assert.Equal((LogLevel.Warning, "Cue 'a' failed with bad_request.", null), Assert.Single(log.Entries));
    }

    [Fact]
    public async Task Successful_calls_log_nothing()
    {
        await Host(With("a", c => c.Data.WriteNullValue())).HandleAsync("""{"id":1,"route":"a"}""");
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task Cancelled_calls_log_nothing()
    {
        var table = With("a", c => c.CancellationToken.ThrowIfCancellationRequested());
        await Host(table).HandleAsync("""{"id":1,"route":"a"}""", new CancellationToken(canceled: true));
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task A_failing_logger_still_answers()
    {
        var services = new FakeServices(typeof(ILoggerFactory), new ListLogger { Throws = true });
        var orchestrator = new Orchestrator(Throwing(new InvalidOperationException("kaboom")), services);
        Assert.Equal(
            """{"id":1,"ok":false,"error":{"code":"internal","message":"kaboom"}}""",
            await orchestrator.HandleAsync("""{"id":1,"route":"a"}"""));
    }

    [Theory]
    [InlineData("""{"id":1,"route":"a"}""", LogLevel.Error, "Cue 'a' failed with internal.")]
    [InlineData("""{"id":1,"route":"nope"}""", LogLevel.Warning, "No cue matches route 'nope'.")]
    [InlineData("""{"id":1}""", LogLevel.Warning, "Rejected a request: Missing route.")]
    public async Task Repeated_failures_are_logged_once_a_second(string request, LogLevel level, string message)
    {
        var host = Host(Throwing(new InvalidOperationException("kaboom")));
        for (var i = 0; i < 50; i++) await host.HandleAsync(request);
        time.Advance(999);
        await host.HandleAsync(request);
        Assert.Equal((level, message), Assert.Single(Lines));
        time.Advance(1);
        await host.HandleAsync(request);
        time.Advance(1000);
        await host.HandleAsync(request);
        Assert.Equal([(level, message), (level, message + " Repeats not logged: 50."), (level, message)], Lines);
    }

    [Fact]
    public async Task Failures_that_take_turns_are_each_logged_once()
    {
        var attempt = 0;
        var table = With("a", (Action<CueCall>)(_ => throw new InvalidOperationException(attempt++ % 2 == 0 ? "odd" : "even")))
            .Add("b", _ => throw new InvalidOperationException("odd"));
        var host = Host(table);
        for (var i = 0; i < 10; i++)
        {
            await host.HandleAsync("""{"id":1,"route":"a"}""");
            await host.HandleAsync("""{"id":1,"route":"a"}""");
            await host.HandleAsync("""{"id":1,"route":"b"}""");
        }
        Assert.Equal(["odd", "even", "odd"], log.Entries.Select(e => e.Exception!.Message));
    }

    [Fact]
    public async Task Different_failures_are_all_logged()
    {
        var host = Host(FakeRouteTable.Empty);
        for (var i = 0; i < 1000; i++) await host.HandleAsync($$"""{"id":1,"route":"r{{i}}"}""");
        Assert.Equal(1000, log.Entries.Count);
    }

    [Fact]
    public async Task The_same_failure_from_many_threads_is_logged_once()
    {
        var host = Host(Throwing(new InvalidOperationException("kaboom")));
        await Parallel.ForAsync(0, 1000, async (_, _) => await host.HandleAsync("""{"id":1,"route":"a"}"""));
        Assert.Single(log.Entries);
        time.Advance(1000);
        await host.HandleAsync("""{"id":1,"route":"a"}""");
        Assert.Equal("Cue 'a' failed with internal. Repeats not logged: 999.", log.Entries[1].Message);
    }

    [Theory]
    [InlineData(249, null)]
    [InlineData(250, "Cue 'a' took 250 ms.")]
    [InlineData(3000, "Cue 'a' took 3000 ms.")]
    public async Task Slow_calls_are_logged(int milliseconds, string? message)
    {
        var table = With("a", async _ =>
        {
            await Task.Yield();
            time.Advance(milliseconds);
        });
        await Host(table).HandleAsync("""{"id":1,"route":"a"}""");
        Assert.Equal(message is null ? [] : [(LogLevel.Information, message)], Lines);
    }

    [Fact]
    public async Task Slow_calls_that_fail_are_logged_as_both()
    {
        var table = With("a", (Action<CueCall>)(_ =>
        {
            time.Advance(300);
            throw new InvalidOperationException("kaboom");
        }));
        await Host(table).HandleAsync("""{"id":1,"route":"a"}""");
        Assert.Equal([(LogLevel.Error, "Cue 'a' failed with internal."), (LogLevel.Information, "Cue 'a' took 300 ms.")], Lines);
    }

    [Fact]
    public async Task Slow_calls_that_are_cancelled_log_nothing()
    {
        using var stopping = new CancellationTokenSource();
        var table = With("a", c =>
        {
            time.Advance(300);
            stopping.Cancel();
            c.CancellationToken.ThrowIfCancellationRequested();
        });
        await Host(table).HandleAsync("""{"id":1,"route":"a"}""", stopping.Token);
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task A_failing_logger_still_answers_slow_calls()
    {
        var table = With("a", c =>
        {
            time.Advance(300);
            c.Data.WriteNullValue();
        });
        var services = new FakeServices(typeof(ILoggerFactory), new ListLogger { Throws = true });
        var orchestrator = new Orchestrator(table, services, new OrchestratorOptions { Time = time });
        Assert.Equal("""{"id":1,"ok":true,"data":null}""", await orchestrator.HandleAsync("""{"id":1,"route":"a"}"""));
    }
}
