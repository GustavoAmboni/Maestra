namespace Maestro.Photino.Tests;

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
    public void Send_runs_on_the_window_dispatcher()
    {
        var log = new List<string>();
        var channel = new PhotinoChannel(
            _ => { },
            message => log.Add("send " + message),
            work =>
            {
                log.Add("dispatch");
                work();
            });

        channel.Send("x");

        Assert.Equal(["dispatch", "send x"], log);
    }
}
