using System.Collections.Concurrent;
using static Maestra.Tests.Orchestration.FakeRouteTable;

namespace Maestra.Tests.Orchestration;

public class ChannelTests
{
    [Fact]
    public void InMemory_pair_delivers_to_the_other_side()
    {
        var (host, client) = InMemoryChannel.CreatePair();
        string? atHost = null;
        string? atClient = null;
        host.MessageReceived += m => atHost = m;
        client.MessageReceived += m => atClient = m;

        client.Send("to host");
        host.Send("to client");

        Assert.Equal("to host", atHost);
        Assert.Equal("to client", atClient);
    }

    [Fact]
    public async Task Bridge_answers_each_message()
    {
        var (host, client) = InMemoryChannel.CreatePair();
        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.MessageReceived += m => received.TrySetResult(m);
        using var bridge = new MessageBridge(new Orchestrator(With("a", c => c.Data.WriteNumberValue(1))), host);

        client.Send("""{"id":1,"route":"a"}""");

        Assert.Equal("""{"id":1,"ok":true,"data":1}""", await received.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Slow_call_does_not_block_a_fast_one()
    {
        var gate = new TaskCompletionSource();
        var table = FakeRouteTable.Empty
            .Add("slow", async c =>
            {
                await gate.Task;
                c.Data.WriteNullValue();
            })
            .Add("fast", c =>
            {
                c.Data.WriteNullValue();
                return ValueTask.CompletedTask;
            });
        var (host, client) = InMemoryChannel.CreatePair();
        var received = new BlockingCollection<string>();
        client.MessageReceived += received.Add;
        using var bridge = new MessageBridge(new Orchestrator(table), host);

        client.Send("""{"id":1,"route":"slow"}""");
        client.Send("""{"id":2,"route":"fast"}""");

        Assert.True(received.TryTake(out var first, TimeSpan.FromSeconds(5)));
        gate.SetResult();
        Assert.True(received.TryTake(out var second, TimeSpan.FromSeconds(5)));
        Assert.Equal("""{"id":2,"ok":true,"data":null}""", first);
        Assert.Equal("""{"id":1,"ok":true,"data":null}""", second);
    }

    [Fact]
    public void Calls_waiting_for_a_thread_count_towards_the_limit()
    {
        const int limit = 200;
        using var gate = new ManualResetEventSlim();
        var orchestrator = new Orchestrator(
            With("blocking", c =>
            {
                gate.Wait();
                c.Data.WriteNullValue();
            }),
            options: new OrchestratorOptions { MaxConcurrentCalls = limit });
        var (host, client) = InMemoryChannel.CreatePair();
        var received = new BlockingCollection<string>();
        client.MessageReceived += received.Add;
        using var bridge = new MessageBridge(orchestrator, host);

        for (var id = 1; id <= limit + 1; id++) client.Send("{\"id\":" + id + ",\"route\":\"blocking\"}");

        Assert.True(received.TryTake(out var refused));
        Assert.Equal("""{"id":201,"ok":false,"error":{"code":"busy","message":"Too many concurrent calls."}}""", refused);
        gate.Set();
        for (var i = 0; i < limit; i++)
        {
            Assert.True(received.TryTake(out var answer, TimeSpan.FromSeconds(10)));
            Assert.EndsWith("\"ok\":true,\"data\":null}", answer);
        }
    }

    [Fact]
    public async Task Disposing_the_bridge_cancels_running_calls()
    {
        var started = new TaskCompletionSource();
        var cancelled = new TaskCompletionSource();
        var (host, client) = InMemoryChannel.CreatePair();
        var bridge = new MessageBridge(new Orchestrator(With("a", async c =>
        {
            using var registration = c.CancellationToken.Register(cancelled.SetResult);
            started.SetResult();
            await cancelled.Task;
        })), host);

        client.Send("""{"id":1,"route":"a"}""");
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        bridge.Dispose();

        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Disposed_bridge_stops_answering()
    {
        var (host, client) = InMemoryChannel.CreatePair();
        var received = 0;
        client.MessageReceived += _ => Interlocked.Increment(ref received);
        var bridge = new MessageBridge(new Orchestrator(With("a", c => c.Data.WriteNullValue())), host);

        bridge.Dispose();
        client.Send("""{"id":1,"route":"a"}""");
        await Task.Delay(200);

        Assert.Equal(0, received);
    }
}
