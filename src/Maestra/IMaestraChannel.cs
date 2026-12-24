namespace Maestra;

public interface IMaestraChannel
{
    event Action<string>? MessageReceived;

    void Send(string message);
}
