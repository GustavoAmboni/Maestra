using System.Buffers;
using System.Buffers.Binary;

namespace Maestra.Ipc;

public static class FrameWriter
{
    public static async ValueTask WriteAsync(Stream stream, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
    {
        var frame = ArrayPool<byte>.Shared.Rent(4 + payload.Length);
        try
        {
            BinaryPrimitives.WriteInt32LittleEndian(frame, payload.Length);
            payload.Span.CopyTo(frame.AsSpan(4));
            await stream.WriteAsync(frame.AsMemory(0, 4 + payload.Length), cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(frame);
        }
    }
}
