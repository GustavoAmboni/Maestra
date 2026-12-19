using System.Text;
using Maestro.Ipc;

namespace Maestro.Tests.Ipc;

public class FrameTests
{
    static byte[] Frames(params string[] messages)
    {
        var output = new MemoryStream();
        foreach (var message in messages) FrameWriter.WriteAsync(output, Encoding.UTF8.GetBytes(message)).AsTask().Wait();
        return output.ToArray();
    }

    static async Task<string?> ReadText(FrameReader reader) =>
        await reader.ReadAsync() is { } frame ? Encoding.UTF8.GetString(frame.Span) : null;

    [Fact]
    public void Writer_prefixes_a_little_endian_length() =>
        Assert.Equal(new byte[] { 2, 0, 0, 0, 0x68, 0x69 }, Frames("hi"));

    [Fact]
    public async Task Frames_survive_one_byte_reads()
    {
        using var reader = new FrameReader(new ChunkedStream(Frames("one", "", "three"), 1), 1024);

        Assert.Equal("one", await ReadText(reader));
        Assert.Equal("", await ReadText(reader));
        Assert.Equal("three", await ReadText(reader));
        Assert.Null(await ReadText(reader));
    }

    [Fact]
    public async Task Several_frames_in_one_read_are_all_returned()
    {
        using var reader = new FrameReader(new ChunkedStream(Frames("a", "b"), 4096), 1024);

        Assert.Equal("a", await ReadText(reader));
        Assert.Equal("b", await ReadText(reader));
    }

    [Fact]
    public async Task Frames_larger_than_the_buffer_are_read()
    {
        var big = new string('x', 10_000);
        using var reader = new FrameReader(new ChunkedStream(Frames(big, "after"), 700), 20_000);

        Assert.Equal(big, await ReadText(reader));
        Assert.Equal("after", await ReadText(reader));
    }

    [Fact]
    public async Task Oversized_frame_is_rejected_after_reading_only_the_header()
    {
        var stream = new ChunkedStream(Frames(new string('x', 17)), 1);
        using var reader = new FrameReader(stream, 16);

        await Assert.ThrowsAsync<InvalidDataException>(() => reader.ReadAsync().AsTask());
        Assert.Equal(4, stream.BytesServed);
    }

    [Fact]
    public async Task End_of_stream_mid_frame_throws()
    {
        var data = Frames("hello")[..6];
        using var reader = new FrameReader(new ChunkedStream(data, 1), 1024);

        await Assert.ThrowsAsync<EndOfStreamException>(() => reader.ReadAsync().AsTask());
    }

    [Fact]
    public async Task End_of_stream_mid_header_throws()
    {
        using var reader = new FrameReader(new ChunkedStream([1, 0], 1), 1024);

        await Assert.ThrowsAsync<EndOfStreamException>(() => reader.ReadAsync().AsTask());
    }
}
