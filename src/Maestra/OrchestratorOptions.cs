namespace Maestra;

public sealed class OrchestratorOptions
{
    public int MaxMessageBytes { get; init; } = 16 * 1024 * 1024;
    public int MaxConcurrentCalls { get; init; } = 1024;
    public Func<Exception, string?>? ErrorCode { get; init; }
    internal TimeProvider Time { get; init; } = TimeProvider.System;
}
