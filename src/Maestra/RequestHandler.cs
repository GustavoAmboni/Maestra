using System.Buffers;

namespace Maestra;

public delegate ValueTask RequestHandler(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken);
