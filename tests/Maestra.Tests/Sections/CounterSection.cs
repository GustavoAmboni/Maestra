namespace Maestra.Tests.Sections;

public interface ICounter
{
    int Next();
}

[Maestra]
public class CounterSection(ICounter counter)
{
    [Cue("counter/next")]
    public int Next() => counter.Next();
}
