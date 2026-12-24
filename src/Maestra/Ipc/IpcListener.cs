using System.Buffers;
using System.Collections.Concurrent;
using System.IO.Pipes;

namespace Maestra.Ipc;

public sealed class IpcListener : IAsyncDisposable
{
    const int PendingInstances = 4;

    static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);

    readonly string pipeName;
    readonly RequestHandler handler;
    readonly IpcOptions options;
    readonly CancellationTokenSource stopping = new();
    readonly ConcurrentDictionary<NamedPipeServerStream, byte> connections = new();
    readonly Task acceptLoops;

    IpcListener(string pipeName, RequestHandler handler, IpcOptions options)
    {
        this.pipeName = pipeName;
        this.handler = handler;
        this.options = options;
        var first = CreateServer(PipeOptions.FirstPipeInstance);
        acceptLoops = Task.WhenAll(Enumerable.Range(0, PendingInstances).Select(i => Task.Run(() => AcceptLoopAsync(i == 0 ? first : null))));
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

    NamedPipeServerStream CreateServer(PipeOptions extra = PipeOptions.None) =>
        new(
            pipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | extra);

    async Task AcceptLoopAsync(NamedPipeServerStream? server)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                server ??= CreateServer();
                await server.WaitForConnectionAsync(stopping.Token).ConfigureAwait(false);
                connections.TryAdd(server, 0);
                _ = ServeAsync(server);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                if (server is not null) await server.DisposeAsync().ConfigureAwait(false);
                else await Task.Delay(RetryDelay, stopping.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
            server = null;
        }
        if (server is not null) await server.DisposeAsync().ConfigureAwait(false);
    }

    async Task ServeAsync(NamedPipeServerStream server)
    {
        var slots = new SemaphoreSlim(options.MaxPendingCalls);
        var writing = new SemaphoreSlim(1);
        try
        {
            using var reader = new FrameReader(server, options.MaxFrameBytes);
            await slots.WaitAsync(stopping.Token).ConfigureAwait(false);
            while (await reader.ReadAsync(stopping.Token).ConfigureAwait(false) is { } frame)
            {
                var request = frame.ToArray();
                _ = Task.Run(() => RespondAsync(server, request, slots, writing));
                await slots.WaitAsync(stopping.Token).ConfigureAwait(false);
            }
        }
        catch (Exception e) when (IsDisconnect(e) || e is InvalidDataException)
        {
        }
        finally
        {
            connections.TryRemove(server, out _);
            await server.DisposeAsync().ConfigureAwait(false);
        }
    }

    async Task RespondAsync(NamedPipeServerStream server, byte[] request, SemaphoreSlim slots, SemaphoreSlim writing)
    {
        try
        {
            var response = new ArrayBufferWriter<byte>();
            await handler(request, response, stopping.Token).ConfigureAwait(false);
            await writing.WaitAsync(stopping.Token).ConfigureAwait(false);
            try
            {
                await FrameWriter.WriteAsync(server, response.WrittenMemory).ConfigureAwait(false);
            }
            finally
            {
                writing.Release();
            }
        }
        catch (Exception e)
        {
            await server.DisposeAsync().ConfigureAwait(false);
            if (!IsDisconnect(e)) throw;
        }
        finally
        {
            slots.Release();
        }
    }

    static bool IsDisconnect(Exception e) => e is IOException or OperationCanceledException or ObjectDisposedException;
}
