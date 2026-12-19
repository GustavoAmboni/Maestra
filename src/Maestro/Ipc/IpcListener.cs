using System.Buffers;
using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Threading.Channels;

namespace Maestro.Ipc;

public sealed class IpcListener : IAsyncDisposable
{
    readonly string pipeName;
    readonly RequestHandler handler;
    readonly IpcOptions options;
    readonly CancellationTokenSource stopping = new();
    readonly ConcurrentDictionary<NamedPipeServerStream, byte> connections = new();
    const int PendingInstances = 4;

    readonly Task acceptLoops;

    IpcListener(string pipeName, RequestHandler handler, IpcOptions options)
    {
        this.pipeName = pipeName;
        this.handler = handler;
        this.options = options;
        acceptLoops = Task.WhenAll(Enumerable.Range(0, PendingInstances).Select(_ => Task.Run(AcceptLoopAsync)));
    }

    public static IpcListener Start(string address, RequestHandler handler, IpcOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return new IpcListener(IpcAddress.ToPipeName(address), handler, options ?? new IpcOptions());
    }

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync().ConfigureAwait(false);
        await acceptLoops.ConfigureAwait(false);
        foreach (var connection in connections.Keys)
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    async Task AcceptLoopAsync()
    {
        while (!stopping.IsCancellationRequested)
        {
            var server = new NamedPipeServerStream(
                pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await server.WaitForConnectionAsync(stopping.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                return;
            }
            connections.TryAdd(server, 0);
            _ = ServeAsync(server);
        }
    }

    async Task ServeAsync(NamedPipeServerStream server)
    {
        var outgoing = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
        var writeLoop = WriteLoopAsync(server, outgoing.Reader);
        try
        {
            using var reader = new FrameReader(server, options.MaxFrameBytes);
            while (await reader.ReadAsync(stopping.Token).ConfigureAwait(false) is { } frame)
            {
                var request = frame.ToArray();
                _ = Task.Run(() => DispatchAsync(request, outgoing.Writer));
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or OperationCanceledException or ObjectDisposedException)
        {
        }
        finally
        {
            outgoing.Writer.TryComplete();
            connections.TryRemove(server, out _);
            await server.DisposeAsync().ConfigureAwait(false);
            try
            {
                await writeLoop.ConfigureAwait(false);
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException)
            {
            }
        }
    }

    async Task DispatchAsync(byte[] request, ChannelWriter<byte[]> outgoing)
    {
        var response = new ArrayBufferWriter<byte>();
        await handler(request, response, stopping.Token).ConfigureAwait(false);
        outgoing.TryWrite(response.WrittenSpan.ToArray());
    }

    static async Task WriteLoopAsync(Stream stream, ChannelReader<byte[]> outgoing)
    {
        await foreach (var message in outgoing.ReadAllAsync().ConfigureAwait(false))
        {
            await FrameWriter.WriteAsync(stream, message).ConfigureAwait(false);
        }
    }
}
