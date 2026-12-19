namespace Maestro;

public interface IMaestroChannel
{
    event Action<string>? MessageReceived;

    void Send(string message);
}
