using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Maestro.Tests.Orchestration;

public sealed class FakeRouteTable : IRouteTable
{
    readonly Dictionary<string, CueHandler> handlers = new();

    public static FakeRouteTable Empty => new();

    public static FakeRouteTable With(string route, Action<CueCall> handler) =>
        new FakeRouteTable().Add(route, call => { handler(call); return ValueTask.CompletedTask; });

    public static FakeRouteTable With(string route, Func<CueCall, ValueTask> handler) =>
        new FakeRouteTable().Add(route, call => handler(call));

    public FakeRouteTable Add(string route, CueHandler handler)
    {
        handlers[route] = handler;
        return this;
    }

    public bool TryMatch(string route, [NotNullWhen(true)] out CueHandler? handler, out RouteValues values)
    {
        values = RouteValues.Empty;
        return handlers.TryGetValue(route, out handler);
    }

    public static async Task<string> Run(string request, IRouteTable table, OrchestratorOptions? options = null)
    {
        var response = new ArrayBufferWriter<byte>();
        await new Orchestrator(table, options: options).HandleAsync(Encoding.UTF8.GetBytes(request), response);
        return Encoding.UTF8.GetString(response.WrittenSpan);
    }
}
