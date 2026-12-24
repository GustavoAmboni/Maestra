using Maestra.Tests.Generated;
using Maestra.Tests.Sections;
using Microsoft.Extensions.Logging;
using static Maestra.Tests.Orchestration.FakeRouteTable;

namespace Maestra.Tests.Orchestration;

public class LoggingTests
{
    readonly ListLogger log = new();

    Orchestrator Host(IRouteTable table, OrchestratorOptions? options = null) =>
        new(table, new FakeServices(typeof(ILoggerFactory), log), options);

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
}
