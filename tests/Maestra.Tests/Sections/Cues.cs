using System.Buffers;
using System.Text;
using System.Text.Json;
using Maestra.Generated;

namespace Maestra.Tests.Sections;

public sealed class FixedCounter(int value) : ICounter
{
    public int Next() => value;
}

public sealed class FakeServices(Type type, object instance) : IServiceProvider
{
    public static readonly FakeServices None = new(typeof(void), new object());

    public object? GetService(Type serviceType) => serviceType == type ? instance : null;
}

public static class Cues
{
    public static readonly IRouteTable Routes = MaestraRoutes.Create(TestJson.Default);

    public static async Task<string> Invoke(string route, string? payload = null, IServiceProvider? services = null, CancellationToken cancellationToken = default)
    {
        Assert.True(Routes.TryMatch(route, out var handler, out var values), $"No match for '{route}'.");
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            var bytes = payload is null ? ReadOnlyMemory<byte>.Empty : Encoding.UTF8.GetBytes(payload);
            await handler(new CueCall(values, bytes, writer, services ?? FakeServices.None, cancellationToken));
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
