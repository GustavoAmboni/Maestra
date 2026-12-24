using System.Buffers;
using System.IO.Pipes;
using System.Text;
using Maestra.Ipc;

namespace Maestra.Tests.Ipc;

public class IpcListenerTests
{
    static string NewName() => "maestra-test-" + Guid.NewGuid().ToString("N");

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

    static async Task SendAll(Stream stream, int count)
    {
        for (var i = 0; i < count; i++) await Send(stream, "x");
    }

    static async Task<string?> Receive(FrameReader reader) =>
        await reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)) is { } frame ? Encoding.UTF8.GetString(frame.Span) : null;

    [Theory]
    [InlineData("ipc://maestra-test", "maestra-test")]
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
    public async Task Clients_that_connect_and_leave_do_not_stop_the_listener()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, Echo);

        for (var i = 0; i < 300; i++)
        {
            var visitor = await Connect(name);
            await visitor.DisposeAsync();
        }

        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024);
        await Send(client, "still here");
        Assert.Equal("still here", await Receive(reader));
    }

    [Theory]
    [InlineData("ipc://anonymous")]
    public void Start_reports_a_name_it_cannot_listen_on(string address) =>
        Assert.ThrowsAny<Exception>(() => IpcListener.Start(address, Echo));

    [Fact]
    public async Task Start_reports_a_name_already_in_use()
    {
        var address = "ipc://" + NewName();
        await using var first = IpcListener.Start(address, Echo);

        Assert.ThrowsAny<Exception>(() => IpcListener.Start(address, Echo));
    }

    [Fact]
    public async Task Handler_failure_closes_the_connection()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, (_, _, _) => throw new InvalidOperationException("kaboom"));
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024);

        await Send(client, "hello");

        var closed = await Record.ExceptionAsync(async () => Assert.Null(await Receive(reader)));
        Assert.True(closed is null or IOException, closed?.ToString());
    }

    [Fact]
    public async Task Connection_is_not_read_while_too_many_calls_are_pending()
    {
        var name = NewName();
        var gate = new TaskCompletionSource();
        var limitReached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;
        await using var listener = IpcListener.Start(
            "ipc://" + name,
            async (request, response, cancellationToken) =>
            {
                if (Interlocked.Increment(ref started) == 2) limitReached.SetResult();
                await gate.Task.WaitAsync(cancellationToken);
                response.Write(request.Span);
            },
            new IpcOptions { MaxPendingCalls = 2 });
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024);

        var sends = SendAll(client, 5);
        await limitReached.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(300);
        Assert.Equal(2, Volatile.Read(ref started));

        gate.SetResult();
        for (var i = 0; i < 5; i++) Assert.Equal("x", await Receive(reader));
        await sends;
    }

    [Fact]
    public async Task Connection_is_not_read_while_responses_are_not_read()
    {
        var name = NewName();
        var limitReached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;
        await using var listener = IpcListener.Start(
            "ipc://" + name,
            (_, response, _) =>
            {
                if (Interlocked.Increment(ref started) == 2) limitReached.SetResult();
                response.Write(new byte[1024 * 1024]);
                return ValueTask.CompletedTask;
            },
            new IpcOptions { MaxPendingCalls = 2 });
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024 * 1024);

        var sends = SendAll(client, 5);
        await limitReached.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(300);
        Assert.Equal(2, Volatile.Read(ref started));

        for (var i = 0; i < 5; i++) Assert.Equal(1024 * 1024, (await Receive(reader))!.Length);
        await sends;
    }

    [Fact]
    public async Task Calls_in_flight_together_each_get_their_whole_response()
    {
        var name = NewName();
        await using var listener = IpcListener.Start("ipc://" + name, Echo);
        await using var client = await Connect(name);
        using var reader = new FrameReader(client, 1024 * 1024);
        var requests = Enumerable.Range(0, 2000).Select(i => i + ":" + new string('x', i % 200 == 0 ? 100_000 : i % 50)).ToList();

        var sends = Task.Run(async () =>
        {
            foreach (var request in requests) await Send(client, request);
        });
        var responses = new List<string?>();
        for (var i = 0; i < requests.Count; i++) responses.Add(await Receive(reader));
        await sends;

        Assert.Equal(requests.Order(StringComparer.Ordinal), responses.Order(StringComparer.Ordinal));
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
