using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Maestra;

public sealed class MessageBridge : IDisposable
{
    readonly Orchestrator orchestrator;
    readonly IMaestraChannel channel;
    readonly JsonSerializerOptions? json;
    readonly CancellationTokenSource stopping = new();

    public MessageBridge(Orchestrator orchestrator, IMaestraChannel channel, IJsonTypeInfoResolver? json = null)
    {
        this.orchestrator = orchestrator;
        this.channel = channel;
        if (json is not null)
        {
            this.json = CueRuntime.JsonOptions(json);
            this.json.MakeReadOnly();
        }
        channel.MessageReceived += OnMessage;
    }

    public void Emit(string name) => SendEvent(name, "null"u8);

    public void Emit<T>(string name, T data)
    {
        if (json is null) throw new InvalidOperationException("Pass your JSON context to the MessageBridge to emit data.");
        if (!json.TryGetTypeInfo(typeof(T), out var typeInfo))
        {
            throw new InvalidOperationException($"The JSON context passed to the MessageBridge has no metadata for {typeof(T).Name}.");
        }
        SendEvent(name, JsonSerializer.SerializeToUtf8Bytes(data, (JsonTypeInfo<T>)typeInfo));
    }

    public void Dispose()
    {
        channel.MessageReceived -= OnMessage;
        stopping.Cancel();
    }

    void SendEvent(string name, ReadOnlySpan<byte> data)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (stopping.IsCancellationRequested) return;
        var message = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(message, Orchestrator.EnvelopeOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("event", name);
            writer.WritePropertyName("data");
            writer.WriteRawValue(data, skipInputValidation: true);
            writer.WriteEndObject();
        }
        channel.Send(Encoding.UTF8.GetString(message.WrittenSpan));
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
