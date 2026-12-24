using System.Collections.Concurrent;
using System.Text.Json.Serialization.Metadata;
using Maestra.Tests.Sections;
using static Maestra.Tests.Orchestration.FakeRouteTable;

namespace Maestra.Tests.Orchestration;

public class EventTests
{
    readonly ConcurrentQueue<string> received = new();

    MessageBridge Connect(IRouteTable? table = null, IJsonTypeInfoResolver? json = null)
    {
        var (host, client) = InMemoryChannel.CreatePair();
        client.MessageReceived += received.Enqueue;
        return new MessageBridge(new Orchestrator(table ?? FakeRouteTable.Empty), host, json);
    }

    [Fact]
    public void Data_is_written_like_a_cue_result()
    {
        Connect(json: TestJson.Default).Emit("user.changed", new UpdateUser("Ana", "ana@example.com"));
        Assert.Equal("""{"event":"user.changed","data":{"name":"Ana","email":"ana@example.com"}}""", Assert.Single(received));
    }

    [Fact]
    public void An_event_needs_no_data()
    {
        Connect().Emit("app.closing");
        Assert.Equal("""{"event":"app.closing","data":null}""", Assert.Single(received));
    }

    [Fact]
    public void Data_needs_a_json_context() =>
        Assert.Equal(
            "Pass your JSON context to the MessageBridge to emit data.",
            Assert.Throws<InvalidOperationException>(() => Connect().Emit("x", 1)).Message);

    [Fact]
    public void Data_needs_a_known_type() =>
        Assert.Equal(
            "The JSON context passed to the MessageBridge has no metadata for Version.",
            Assert.Throws<InvalidOperationException>(() => Connect(json: TestJson.Default).Emit("x", new Version(1, 0))).Message);

    [Fact]
    public void An_event_needs_a_name() => Assert.Throws<ArgumentException>(() => Connect().Emit(""));

    [Fact]
    public void A_disposed_bridge_emits_nothing()
    {
        var bridge = Connect(json: TestJson.Default);
        bridge.Dispose();
        bridge.Emit("progress", 1);
        bridge.Emit("app.closing");
        Assert.Empty(received);
    }

    [Fact]
    public void Events_can_come_from_many_threads()
    {
        using var bridge = Connect(json: TestJson.Default);
        Parallel.For(0, 1000, i => bridge.Emit("n", i));
        Assert.Equal(
            Enumerable.Range(0, 1000).Select(i => $$"""{"event":"n","data":{{i}}}""").Order(),
            received.Order());
    }

    [Fact]
    public void Events_from_a_cue_arrive_before_its_response()
    {
        MessageBridge? bridge = null;
        var (host, client) = InMemoryChannel.CreatePair();
        var messages = new BlockingCollection<string>();
        client.MessageReceived += messages.Add;
        var table = With("a", c =>
        {
            bridge!.Emit("progress", 1);
            c.Data.WriteNullValue();
        });
        using (bridge = new MessageBridge(new Orchestrator(table), host, TestJson.Default))
        {
            client.Send("""{"id":1,"route":"a"}""");
            Assert.True(messages.TryTake(out var first, TimeSpan.FromSeconds(5)));
            Assert.True(messages.TryTake(out var second, TimeSpan.FromSeconds(5)));
            Assert.Equal("""{"event":"progress","data":1}""", first);
            Assert.Equal("""{"id":1,"ok":true,"data":null}""", second);
        }
    }
}
