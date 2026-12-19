using System.Buffers;
using System.IO.Pipes;
using System.Text;
using Maestro.Ipc;

namespace Maestro.Tests.Ipc;

public class IpcListenerTests
{
    static string NewName() => "maestro-test-" + Guid.NewGuid().ToString("N");

    static ValueTask Echo(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken)
    {
        response.Write(request.Span);
        return ValueTask.CompletedTask;
    }

    static async Task<NamedPipeClientStream> Connect(string name, int timeoutMs = 5000)
    {
        var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await client.ConnectAsync(timeoutMs);
        return client;
    }

    static Task Send(Stream stream, string text) => FrameWriter.WriteAsync(stream, Encoding.UTF8.GetBytes(text)).AsTask();

    static async Task<string?> Receive(FrameReader reader) =>
        await reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)) is { } frame ? Encoding.UTF8.GetString(frame.Span) : null;

    [Theory]
    [InlineData("ipc://maestro-test", "maestro-test")]
    [InlineData("ipc://a.b-c_d", "a.b-c_d")]
    public void Address_maps_to_a_pipe_name(string address, string expected) =>
        Assert.Equal(expected, IpcAddress.ToPipeName(address));

    [Theory]
    [InlineData("http://x")]
    [InlineData("ipc://")]
    [InlineData("ipc://a/b")]
    [InlineData("ipc://a\\b")]
    [InlineData("IPC://x")]
    public void Invalid_addresses_are_rejected(string address) =>
        Assert.Throws<ArgumentException>(() => IpcAddress.ToPipeName(address));

    [Fact]
    public async Task Request_round_trips()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, Echo);
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024);

        await Send(client, "hello");

        Assert.Equal("hello", await Receive(reader));
    }

    [Fact]
    public async Task Fast_response_overtakes_slow_one_on_the_same_connection()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, async (request, response, cancellationToken) =>
        {
            if (Encoding.UTF8.GetString(request.Span) == "slow") await Task.Delay(300, cancellationToken);
            response.Write(request.Span);
        });
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024);

        await Send(client, "slow");
        await Send(client, "fast");

        Assert.Equal("fast", await Receive(reader));
        Assert.Equal("slow", await Receive(reader));
    }

    [Fact]
    public async Task Many_clients_are_served_at_once()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, Echo);

        var clients = new List<NamedPipeClientStream>();
        for (var i = 0; i < 20; i++) clients.Add(await Connect(name));

        var replies = await Task.WhenAll(clients.Select(async (client, i) =>
        {
            using var reader = new FrameReader(client, 1024);
            await Send(client, "client " + i);
            return await Receive(reader);
        }));

        Assert.Equal(Enumerable.Range(0, 20).Select(i => "client " + i), replies);
        foreach (var client in clients) await client.DisposeAsync();
    }

    [Fact]
    public async Task Oversized_frame_closes_only_that_connection()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, Echo, new IpcOptions { MaxFrameBytes = 16 });
        await using var bad = await Connect(name);
        using var badReader = new FrameReader(bad, 1024);

        await Send(bad, new string('x', 17));
        var closed = await Record.ExceptionAsync(async () => Assert.Null(await Receive(badReader)));
        Assert.True(closed is null or IOException, closed?.ToString());

        await using var good = await Connect(name);
        using var goodReader = new FrameReader(good, 1024);
        await Send(good, "still here");
        Assert.Equal("still here", await Receive(goodReader));
    }

    [Fact]
    public async Task Dispose_closes_connections_and_stops_listening()
    {
        var name = NewName();
        var listener = IpcListener.Start("ipc://" + name, Echo);
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024);
        await Send(client, "ping");
        Assert.Equal("ping", await Receive(reader));

        await listener.DisposeAsync();

        var closed = await Record.ExceptionAsync(async () => Assert.Null(await Receive(reader)));
        Assert.True(closed is null or IOException, closed?.ToString());
        await Assert.ThrowsAsync<TimeoutException>(() => Connect(name, 500));
    }
}
