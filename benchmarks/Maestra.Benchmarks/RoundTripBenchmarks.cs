using System.IO.Pipes;
using BenchmarkDotNet.Attributes;
using Maestra.Generated;
using Maestra.Ipc;

namespace Maestra.Benchmarks;

[MemoryDiagnoser]
public class RoundTripBenchmarks
{
    const string UserRequest = """{"id":1,"route":"bench/user/42"}""";
    const int CallsInFlight = 1000;

    readonly Orchestrator orchestrator = new(MaestraRoutes.Create(BenchJson.Default));
    InMemoryChannel client = null!;
    MessageBridge bridge = null!;
    TaskCompletionSource<string> reply = null!;
    IpcListener listener = null!;
    NamedPipeClientStream pipe = null!;
    FrameReader reader = null!;
    byte[] framesInFlight = null!;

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

        var frames = new MemoryStream();
        for (var i = 0; i < CallsInFlight; i++) await FrameWriter.WriteAsync(frames, Requests.User);
        framesInFlight = frames.ToArray();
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

    [Benchmark(OperationsPerInvoke = CallsInFlight)]
    public async Task<int> IpcInFlight()
    {
        var sending = pipe.WriteAsync(framesInFlight);
        var bytes = 0;
        for (var i = 0; i < CallsInFlight; i++) bytes += (await reader.ReadAsync())!.Value.Length;
        await sending;
        return bytes;
    }
}
