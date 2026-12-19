using System.Buffers;

namespace Maestro;

public delegate ValueTask RequestHandler(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken);
