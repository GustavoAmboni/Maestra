using System.Buffers;
using System.Buffers.Binary;
using System.Threading.Channels;

namespace Maestra.Ipc;

public static class FrameWriter
{
    const int HeaderBytes = 4;
    const int BatchBytes = 64 * 1024;

    public static ValueTask WriteAsync(Stream stream, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default) =>
        WriteAsync(stream, [payload], HeaderBytes + payload.Length, cancellationToken);

    internal static async ValueTask<int> WritePendingAsync(Stream stream, ChannelReader<ReadOnlyMemory<byte>> pending)
    {
        var payloads = new List<ReadOnlyMemory<byte>>();
        var size = 0;
        while (size < BatchBytes && pending.TryRead(out var payload))
        {
            payloads.Add(payload);
            size += HeaderBytes + payload.Length;
        }
        await WriteAsync(stream, payloads, size, CancellationToken.None).ConfigureAwait(false);
        return payloads.Count;
    }

    static async ValueTask WriteAsync(Stream stream, List<ReadOnlyMemory<byte>> payloads, int size, CancellationToken cancellationToken)
    {
        var frames = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            var offset = 0;
            foreach (var payload in payloads)
            {
                BinaryPrimitives.WriteInt32LittleEndian(frames.AsSpan(offset), payload.Length);
                payload.Span.CopyTo(frames.AsSpan(offset + HeaderBytes));
                offset += HeaderBytes + payload.Length;
            }
            await stream.WriteAsync(frames.AsMemory(0, size), cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(frames);
        }
    }
}
