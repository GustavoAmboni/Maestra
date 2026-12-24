namespace Maestro.Tests.Sections;

public interface ICounter
{
    int Next();
}

[Maestro]
public class CounterSection(ICounter counter)
{
    [Cue("counter/next")]
    public int Next() => counter.Next();
}
