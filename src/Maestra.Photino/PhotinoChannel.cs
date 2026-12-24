using System.Threading.Channels;
using Photino.NET;

namespace Maestra.Photino;

public sealed class PhotinoChannel : IMaestraChannel
{
    const int BatchSize = 64;

    readonly Channel<string> outgoing = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
    readonly Action<string> send;
    readonly Action<Action> dispatch;

    public PhotinoChannel(PhotinoWindow window)
        : this(handler => window.RegisterWebMessageReceivedHandler((_, message) => handler(message)), window.SendWebMessage, work => window.Invoke(work))
    {
    }

    internal PhotinoChannel(Action<Action<string>> subscribe, Action<string> send, Action<Action> dispatch)
    {
        this.send = send;
        this.dispatch = dispatch;
        subscribe(message => MessageReceived?.Invoke(message));
        _ = Task.Run(DrainAsync);
    }

    public event Action<string>? MessageReceived;

    public void Send(string message) => outgoing.Writer.TryWrite(message);

    async Task DrainAsync()
    {
        while (await outgoing.Reader.WaitToReadAsync().ConfigureAwait(false)) dispatch(SendBatch);
    }

    void SendBatch()
    {
        for (var i = 0; i < BatchSize && outgoing.Reader.TryRead(out var message); i++) send(message);
    }
}
