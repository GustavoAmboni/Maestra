namespace Maestro;

public sealed class MessageBridge : IDisposable
{
    readonly Orchestrator orchestrator;
    readonly IMaestroChannel channel;
    volatile bool disposed;

    public MessageBridge(Orchestrator orchestrator, IMaestroChannel channel)
    {
        this.orchestrator = orchestrator;
        this.channel = channel;
        channel.MessageReceived += OnMessage;
    }

    public void Dispose()
    {
        disposed = true;
        channel.MessageReceived -= OnMessage;
    }

    void OnMessage(string message) => _ = Task.Run(() => RespondAsync(message));

    async Task RespondAsync(string message)
    {
        var response = await orchestrator.HandleAsync(message).ConfigureAwait(false);
        if (!disposed) channel.Send(response);
    }
}
