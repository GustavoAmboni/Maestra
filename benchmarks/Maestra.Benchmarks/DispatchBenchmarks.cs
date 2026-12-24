using System.Buffers;
using BenchmarkDotNet.Attributes;
using Maestra.Generated;

namespace Maestra.Benchmarks;

[MemoryDiagnoser]
public class DispatchBenchmarks
{
    readonly Orchestrator orchestrator = new(MaestraRoutes.Create(BenchJson.Default));
    readonly ArrayBufferWriter<byte> response = new();

    [Benchmark(Baseline = true)]
    public ValueTask RouteValue()
    {
        response.ResetWrittenCount();
        return orchestrator.HandleAsync(Requests.User, response);
    }

    [Benchmark]
    public ValueTask SmallPayload()
    {
        response.ResetWrittenCount();
        return orchestrator.HandleAsync(Requests.SmallEcho, response);
    }

    [Benchmark]
    public ValueTask LargePayload()
    {
        response.ResetWrittenCount();
        return orchestrator.HandleAsync(Requests.LargeEcho, response);
    }
}
