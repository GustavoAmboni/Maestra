using static Maestra.Tests.Orchestration.FakeRouteTable;

namespace Maestra.Tests.Orchestration;

public class LimitTests
{
    [Fact]
    public async Task Calls_over_the_limit_are_busy()
    {
        var gate = new TaskCompletionSource();
        var orchestrator = new Orchestrator(
            With("slow", async c =>
            {
                await gate.Task;
                c.Data.WriteNullValue();
            }),
            options: new OrchestratorOptions { MaxConcurrentCalls = 2 });

        var first = orchestrator.HandleAsync("""{"id":1,"route":"slow"}""");
        var second = orchestrator.HandleAsync("""{"id":2,"route":"slow"}""");
        var third = await orchestrator.HandleAsync("""{"id":3,"route":"slow"}""");
        gate.SetResult();

        Assert.Equal("""{"id":3,"ok":false,"error":{"code":"busy","message":"Too many concurrent calls."}}""", third);
        Assert.Equal("""{"id":1,"ok":true,"data":null}""", await first);
        Assert.Equal("""{"id":2,"ok":true,"data":null}""", await second);
        Assert.Equal("""{"id":4,"ok":true,"data":null}""", await orchestrator.HandleAsync("""{"id":4,"route":"slow"}"""));
    }

    [Fact]
    public async Task Messages_over_the_size_limit_are_rejected_with_their_id()
    {
        var calls = 0;
        var table = With("a", c =>
        {
            calls++;
            c.Data.WriteNullValue();
        });
        var request = "{\"id\":1,\"route\":\"a\",\"payload\":\"" + new string('x', 64) + "\"}";

        var response = await Run(request, table, new OrchestratorOptions { MaxMessageBytes = 64 });

        Assert.Equal("""{"id":1,"ok":false,"error":{"code":"bad_request","message":"Message too large."}}""", response);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Responses_over_the_size_limit_become_errors() =>
        Assert.Equal(
            """{"id":1,"ok":false,"error":{"code":"internal","message":"Response too large."}}""",
            await Run(
                """{"id":1,"route":"a"}""",
                With("a", c => c.Data.WriteStringValue(new string('x', 200))),
                new OrchestratorOptions { MaxMessageBytes = 200 }));

    [Fact]
    public async Task String_and_byte_entry_points_agree()
    {
        var table = With("a", c => c.Data.WriteStringValue("é"));

        Assert.Equal(
            await Run("""{"id":1,"route":"a"}""", table),
            await new Orchestrator(table).HandleAsync("""{"id":1,"route":"a"}"""));
    }
}
