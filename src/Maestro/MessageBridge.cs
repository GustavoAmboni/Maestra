using System.Buffers;
using System.Text;

namespace Maestro;

public sealed class MessageBridge : IDisposable
{
    readonly Orchestrator orchestrator;
    readonly IMaestroChannel channel;
    readonly CancellationTokenSource stopping = new();

    public MessageBridge(Orchestrator orchestrator, IMaestroChannel channel)
    {
        this.orchestrator = orchestrator;
        this.channel = channel;
        channel.MessageReceived += OnMessage;
    }

    public void Dispose()
    {
        channel.MessageReceived -= OnMessage;
        stopping.Cancel();
    }

    void OnMessage(string message)
    {
        if (orchestrator.TryEnter())
        {
            _ = Task.Run(() => RespondAsync(message));
            return;
        }
        var busy = new ArrayBufferWriter<byte>();
        Orchestrator.WriteBusy(Encoding.UTF8.GetBytes(message), busy);
        channel.Send(Encoding.UTF8.GetString(busy.WrittenSpan));
    }

    async Task RespondAsync(string message)
    {
        var response = new ArrayBufferWriter<byte>();
        await orchestrator.RunAsync(Encoding.UTF8.GetBytes(message), response, stopping.Token).ConfigureAwait(false);
        if (!stopping.IsCancellationRequested) channel.Send(Encoding.UTF8.GetString(response.WrittenSpan));
    }
}
