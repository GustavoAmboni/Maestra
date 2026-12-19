namespace Maestro.Ipc;

public sealed class IpcOptions
{
    public int MaxFrameBytes { get; init; } = 16 * 1024 * 1024;
}
