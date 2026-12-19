using Photino.NET;

namespace Maestro.Photino;

public sealed class PhotinoChannel : IMaestroChannel
{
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
    }

    public event Action<string>? MessageReceived;

    public void Send(string message) => dispatch(() => send(message));
}
