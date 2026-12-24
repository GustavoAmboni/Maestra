namespace Maestro;

public sealed class InMemoryChannel : IMaestroChannel
{
    InMemoryChannel? peer;

    InMemoryChannel()
    {
    }

    public event Action<string>? MessageReceived;

    public static (InMemoryChannel Host, InMemoryChannel Client) CreatePair()
    {
        var host = new InMemoryChannel();
        var client = new InMemoryChannel();
        host.peer = client;
        client.peer = host;
        return (host, client);
    }

    public void Send(string message) => peer!.MessageReceived?.Invoke(message);
}
