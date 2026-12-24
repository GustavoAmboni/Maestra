using System.IO.Pipes;
using BenchmarkDotNet.Attributes;
using Maestra.Generated;
using Maestra.Ipc;

namespace Maestra.Benchmarks;

[MemoryDiagnoser]
public class RoundTripBenchmarks
{
    const string UserRequest = """{"id":1,"route":"bench/user/42"}""";

    readonly Orchestrator orchestrator = new(MaestraRoutes.Create(BenchJson.Default));
    InMemoryChannel client = null!;
    MessageBridge bridge = null!;
    TaskCompletionSource<string> reply = null!;
    IpcListener listener = null!;
    NamedPipeClientStream pipe = null!;
    FrameReader reader = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        var (host, inMemoryClient) = InMemoryChannel.CreatePair();
        client = inMemoryClient;
        client.MessageReceived += message => reply.TrySetResult(message);
        bridge = new MessageBridge(orchestrator, host);

        var name = "maestra-bench-" + Guid.NewGuid().ToString("N");
        listener = IpcListener.Start("ipc://" + name, orchestrator.HandleAsync);
        pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(5000);
        reader = new FrameReader(pipe, 16 * 1024 * 1024);
    }

    [GlobalCleanup]
    public async Task Cleanup()
    {
        bridge.Dispose();
        reader.Dispose();
        await pipe.DisposeAsync();
        await listener.DisposeAsync();
    }

    [Benchmark(Baseline = true)]
    public Task<string> InMemory()
    {
        reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Send(UserRequest);
        return reply.Task;
    }

    [Benchmark]
    public async Task<int> Ipc()
    {
        await FrameWriter.WriteAsync(pipe, Requests.User);
        var frame = await reader.ReadAsync();
        return frame!.Value.Length;
    }
}
