using System.Collections.Concurrent;
using Photino.NET;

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
    public void Nothing_is_sent_until_the_page_has_called()
    {
        Action<string>? fromWindow = null;
        using var sent = new BlockingCollection<string>();
        var channel = new PhotinoChannel(handler => fromWindow = handler, sent.Add, work => work());

        channel.Send("early");
        Assert.False(sent.TryTake(out _, TimeSpan.FromMilliseconds(200)));
        fromWindow!("call");

        Assert.True(sent.TryTake(out var first, TimeSpan.FromSeconds(5)));
        Assert.Equal("early", first);
    }

    [Fact]
    public void Messages_are_not_written_to_the_console()
    {
        var window = new PhotinoWindow();

        _ = new PhotinoChannel(window);

        Assert.Equal(0, window.LogVerbosity);
    }

    [Fact]
    public void Sends_are_batched_on_the_window_dispatcher_in_order()
    {
        using var busy = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        using var done = new CountdownEvent(100);
        var sent = new ConcurrentQueue<string>();
        var dispatches = 0;
        Action<string>? fromWindow = null;
        var channel = new PhotinoChannel(
            handler => fromWindow = handler,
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

        fromWindow!("first call");
        fromWindow("second call");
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
