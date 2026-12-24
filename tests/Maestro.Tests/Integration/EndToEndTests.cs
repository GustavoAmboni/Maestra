using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using Maestro.Generated;
using Maestro.Ipc;
using Maestro.Tests.Sections;

namespace Maestro.Tests.Integration;

public class EndToEndTests
{
    static readonly Orchestrator Orchestrator = new(MaestroRoutes.Create(TestJson.Default));

    [Theory]
    [InlineData("""{"id":1,"route":"fetch/user/42"}""", """{"id":1,"ok":true,"data":{"id":42,"name":"User 42","email":"user42@example.com"}}""")]
    [InlineData("""{"id":2,"route":"update/user/42","payload":{"name":"Ana","email":"ana@example.com"}}""", """{"id":2,"ok":true,"data":{"id":42,"name":"Ana","email":"ana@example.com"}}""")]
    [InlineData("""{"id":3,"route":"/fetch/users/"}""", """{"id":3,"ok":true,"data":[{"id":1,"name":"Ana","email":"ana@example.com"}]}""")]
    [InlineData("""{"id":4,"route":"fetch/user/abc"}""", """{"id":4,"ok":false,"error":{"code":"bad_request","message":"Route value 'abc' is not a valid Int32 for 'id'."}}""")]
    [InlineData("""{"id":5,"route":"update/user/1"}""", """{"id":5,"ok":false,"error":{"code":"bad_request","message":"Missing payload for 'changes'."}}""")]
    [InlineData("""{"id":6,"route":"boom"}""", """{"id":6,"ok":false,"error":{"code":"internal","message":"kaboom"}}""")]
    [InlineData("""{"id":7,"route":"fetch/user/404"}""", """{"id":7,"ok":true,"data":null}""")]
    [InlineData("""{"id":8,"route":"nope"}""", """{"id":8,"ok":false,"error":{"code":"not_found","message":"No cue matches route 'nope'."}}""")]
    public async Task Requests_reach_generated_cues(string request, string expected) =>
        Assert.Equal(expected, await Orchestrator.HandleAsync(request));

    [Fact]
    public void In_memory_channel_round_trips()
    {
        var (host, client) = InMemoryChannel.CreatePair();
        var received = new BlockingCollection<string>();
        client.MessageReceived += received.Add;
        using var bridge = new MessageBridge(Orchestrator, host);

        client.Send("""{"id":1,"route":"fetch/user/42"}""");

        Assert.True(received.TryTake(out var response, TimeSpan.FromSeconds(5)));
        Assert.Equal("""{"id":1,"ok":true,"data":{"id":42,"name":"User 42","email":"user42@example.com"}}""", response);
    }

    [Fact]
    public async Task Ipc_round_trips()
    {
        var name = "maestro-e2e-" + Guid.NewGuid().ToString("N");
        await using var listener = IpcListener.Start("ipc://" + name, Orchestrator.HandleAsync);
        await using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await client.ConnectAsync(5000);
        using var reader = new FrameReader(client, 1024 * 1024);

        await FrameWriter.WriteAsync(client, Encoding.UTF8.GetBytes("""{"id":1,"route":"fetch/user/42"}"""));
        var frame = await reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("""{"id":1,"ok":true,"data":{"id":42,"name":"User 42","email":"user42@example.com"}}""", Encoding.UTF8.GetString(frame!.Value.Span));
    }
}
