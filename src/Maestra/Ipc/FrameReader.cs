using System.Buffers;
using System.Buffers.Binary;

namespace Maestra.Ipc;

public sealed class FrameReader(Stream stream, int maxFrameBytes) : IDisposable
{
    const int HeaderBytes = 4;

    byte[] buffer = ArrayPool<byte>.Shared.Rent(4096);
    int start;
    int end;

    public async ValueTask<ReadOnlyMemory<byte>?> ReadAsync(CancellationToken cancellationToken = default)
    {
        if (!await FillAsync(HeaderBytes, allowEndOfStream: true, cancellationToken).ConfigureAwait(false)) return null;
        var length = BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(start, HeaderBytes));
        if (length < 0 || length > maxFrameBytes)
        {
            throw new InvalidDataException($"Frame of {length} bytes exceeds the limit of {maxFrameBytes} bytes.");
        }
        start += HeaderBytes;
        await FillAsync(length, allowEndOfStream: false, cancellationToken).ConfigureAwait(false);
        var frame = buffer.AsMemory(start, length);
        start += length;
        return frame;
    }

    public void Dispose()
    {
        ArrayPool<byte>.Shared.Return(buffer);
        buffer = [];
    }

    async ValueTask<bool> FillAsync(int needed, bool allowEndOfStream, CancellationToken cancellationToken)
    {
        if (end - start >= needed) return true;
        if (start + needed > buffer.Length)
        {
            var unread = end - start;
            var target = needed > buffer.Length ? ArrayPool<byte>.Shared.Rent(needed) : buffer;
            buffer.AsSpan(start, unread).CopyTo(target);
            if (!ReferenceEquals(target, buffer))
            {
                ArrayPool<byte>.Shared.Return(buffer);
                buffer = target;
            }
            start = 0;
            end = unread;
        }
        while (end - start < needed)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(end), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                if (allowEndOfStream && end == start) return false;
                throw new EndOfStreamException("The stream ended in the middle of a frame.");
            }
            end += read;
        }
        return true;
    }
}
