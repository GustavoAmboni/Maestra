using System.Collections.Concurrent;
using static Maestro.Tests.Orchestration.FakeRouteTable;

namespace Maestro.Tests.Orchestration;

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
