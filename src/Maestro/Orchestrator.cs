using System.Buffers;

namespace Maestro;

public sealed class Orchestrator
{
    public Orchestrator(IRouteTable routes, IServiceProvider? services = null, OrchestratorOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(routes);
    }

    public ValueTask HandleAsync(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public ValueTask<string> HandleAsync(string request, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
