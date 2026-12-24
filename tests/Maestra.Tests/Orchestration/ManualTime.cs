namespace Maestra.Tests.Orchestration;

public sealed class ManualTime : TimeProvider
{
    long now;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => now;

    public void Advance(int milliseconds) => now += TimeSpan.FromMilliseconds(milliseconds).Ticks;
}
