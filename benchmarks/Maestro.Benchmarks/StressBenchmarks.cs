using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using BenchmarkDotNet.Attributes;
using Maestro.Generated;

namespace Maestro.Benchmarks;

[MemoryDiagnoser]
public class StressBenchmarks
{
    readonly Orchestrator orchestrator = new(MaestroRoutes.Create(BenchJson.Default), options: new OrchestratorOptions { MaxConcurrentCalls = 100_000 });
    readonly List<double> fast = new();
    readonly List<double> slow = new();

    [Params(1_000, 10_000)]
    public int Calls { get; set; }

    [IterationCleanup]
    public void Report()
    {
        if (fast.Count == 0) return;
        var memory = Process.GetCurrentProcess().PrivateMemorySize64 / (1024 * 1024);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"// Calls={Calls} fast-p99={P99(fast):F3} ms slow-p99={P99(slow):F3} ms memory={memory} MiB"));
        fast.Clear();
        slow.Clear();
    }

    [Benchmark]
    public async Task MixedLoad()
    {
        var timings = new double[Calls];
        await Task.WhenAll(Enumerable.Range(0, Calls).Select(i =>
        {
            var submitted = Stopwatch.GetTimestamp();
            return Task.Run(async () =>
            {
                await orchestrator.HandleAsync(IsSlow(i) ? Requests.Slow : Requests.User, new ArrayBufferWriter<byte>());
                timings[i] = Stopwatch.GetElapsedTime(submitted).TotalMilliseconds;
            });
        }));
        for (var i = 0; i < Calls; i++) (IsSlow(i) ? slow : fast).Add(timings[i]);
    }

    static bool IsSlow(int call) => call % 10 == 0;

    static double P99(List<double> latencies)
    {
        latencies.Sort();
        return latencies[(int)Math.Ceiling(latencies.Count * 0.99) - 1];
    }
}
