using System.Text.Json;

namespace Maestra;

public readonly struct CueCall(
    RouteValues values,
    ReadOnlyMemory<byte> payload,
    Utf8JsonWriter data,
    IServiceProvider services,
    CancellationToken cancellationToken)
{
    public RouteValues Values { get; } = values;
    public ReadOnlyMemory<byte> Payload { get; } = payload;
    public Utf8JsonWriter Data { get; } = data;
    public IServiceProvider Services { get; } = services;
    public CancellationToken CancellationToken { get; } = cancellationToken;
}
