using System.Buffers;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using Maestro.Generated;

namespace Maestro.Benchmarks;

[MemoryDiagnoser]
public class StressBenchmarks
{
    readonly Orchestrator orchestrator = new(MaestroRoutes.Create(BenchJson.Default), options: new OrchestratorOptions { MaxConcurrentCalls = 100_000 });
    readonly List<double> latencies = new();

    [Params(1_000, 10_000)]
    public int Calls { get; set; }

    [IterationCleanup]
    public void Report()
    {
        if (latencies.Count == 0) return;
        latencies.Sort();
        var p99 = latencies[(int)Math.Ceiling(latencies.Count * 0.99) - 1];
        Console.WriteLine($"// Calls={Calls} p99={p99:F3} ms memory={Process.GetCurrentProcess().PrivateMemorySize64 / (1024 * 1024)} MiB");
        latencies.Clear();
    }

    [Benchmark]
    public async Task MixedLoad()
    {
        var timings = new double[Calls];
        await Task.WhenAll(Enumerable.Range(0, Calls).Select(i => Task.Run(async () =>
        {
            var start = Stopwatch.GetTimestamp();
            await orchestrator.HandleAsync(i % 10 == 0 ? Requests.Slow : Requests.User, new ArrayBufferWriter<byte>());
            timings[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        })));
        lock (latencies) latencies.AddRange(timings);
    }
}
