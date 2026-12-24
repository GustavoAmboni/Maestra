using System.Collections.Concurrent;

namespace Maestra.Photino.Tests;

public class PhotinoChannelTests
{
    [Fact]
    public void Messages_from_the_window_are_raised()
    {
        Action<string>? fromWindow = null;
        var channel = new PhotinoChannel(handler => fromWindow = handler, _ => { }, work => work());
        string? received = null;
        channel.MessageReceived += message => received = message;

        fromWindow!("hello");

        Assert.Equal("hello", received);
    }

    [Fact]
    public void Sends_are_batched_on_the_window_dispatcher_in_order()
    {
        using var busy = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        using var done = new CountdownEvent(100);
        var sent = new ConcurrentQueue<string>();
        var dispatches = 0;
        var channel = new PhotinoChannel(
            _ => { },
            message =>
            {
                sent.Enqueue(message);
                done.Signal();
            },
            work =>
            {
                Interlocked.Increment(ref dispatches);
                entered.Set();
                busy.Wait();
                work();
            });

        channel.Send("0");
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
        for (var i = 1; i < 100; i++) channel.Send(i.ToString());
        Assert.Equal(1, Volatile.Read(ref dispatches));
        Assert.Empty(sent);
        busy.Set();

        Assert.True(done.Wait(TimeSpan.FromSeconds(5)));
        Assert.Equal(Enumerable.Range(0, 100).Select(i => i.ToString()), sent);
        Assert.InRange(Volatile.Read(ref dispatches), 1, 5);
    }
}
