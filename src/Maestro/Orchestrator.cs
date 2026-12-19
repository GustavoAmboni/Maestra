using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Maestro;

public sealed class Orchestrator
{
    static readonly JsonWriterOptions EnvelopeOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    readonly IRouteTable routes;
    readonly IServiceProvider services;
    readonly OrchestratorOptions options;
    int inFlight;

    public Orchestrator(IRouteTable routes, IServiceProvider? services = null, OrchestratorOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(routes);
        this.routes = routes;
        this.services = services ?? EmptyServiceProvider.Instance;
        this.options = options ?? new OrchestratorOptions();
    }

    public async ValueTask HandleAsync(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken = default)
    {
        if (request.Length > options.MaxMessageBytes)
        {
            WriteError(response, null, MaestroErrorCodes.BadRequest, "Message too large.");
            return;
        }
        if (!RequestReader.TryRead(request, out var id, out var route, out var payload, out var error))
        {
            WriteError(response, id, MaestroErrorCodes.BadRequest, error);
            return;
        }
        if (!routes.TryMatch(route, out var handler, out var values))
        {
            WriteError(response, id, MaestroErrorCodes.NotFound, $"No cue matches route '{route}'.");
            return;
        }
        if (Interlocked.Increment(ref inFlight) > options.MaxConcurrentCalls)
        {
            Interlocked.Decrement(ref inFlight);
            WriteError(response, id, MaestroErrorCodes.Busy, "Too many concurrent calls.");
            return;
        }
        try
        {
            var data = new ArrayBufferWriter<byte>();
            await using (var writer = new Utf8JsonWriter(data))
            {
                await handler(new CueCall(values, payload, writer, services, cancellationToken)).ConfigureAwait(false);
            }
            WriteSuccess(response, id, data.WrittenSpan);
        }
        catch (MaestroException e)
        {
            WriteError(response, id, e.Code, e.Message);
        }
        catch (Exception e)
        {
            WriteError(response, id, MaestroErrorCodes.Internal, e.Message);
        }
        finally
        {
            Interlocked.Decrement(ref inFlight);
        }
    }

    public async ValueTask<string> HandleAsync(string request, CancellationToken cancellationToken = default)
    {
        var response = new ArrayBufferWriter<byte>();
        await HandleAsync(Encoding.UTF8.GetBytes(request), response, cancellationToken).ConfigureAwait(false);
        return Encoding.UTF8.GetString(response.WrittenSpan);
    }

    static void WriteSuccess(IBufferWriter<byte> response, long? id, ReadOnlySpan<byte> data)
    {
        using var writer = new Utf8JsonWriter(response, EnvelopeOptions);
        writer.WriteStartObject();
        WriteId(writer, id);
        writer.WriteBoolean("ok", true);
        writer.WritePropertyName("data");
        if (data.IsEmpty) writer.WriteNullValue();
        else writer.WriteRawValue(data, skipInputValidation: true);
        writer.WriteEndObject();
    }

    static void WriteError(IBufferWriter<byte> response, long? id, string code, string message)
    {
        using var writer = new Utf8JsonWriter(response, EnvelopeOptions);
        writer.WriteStartObject();
        WriteId(writer, id);
        writer.WriteBoolean("ok", false);
        writer.WriteStartObject("error");
        writer.WriteString("code", code);
        writer.WriteString("message", message);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    static void WriteId(Utf8JsonWriter writer, long? id)
    {
        if (id is { } value) writer.WriteNumber("id", value);
        else writer.WriteNull("id");
    }
}
