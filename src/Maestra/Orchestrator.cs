using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Maestra;

public sealed class Orchestrator
{
    const int EnvelopeBytes = 64;

    internal static readonly JsonWriterOptions EnvelopeOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    readonly IRouteTable routes;
    readonly IServiceProvider services;
    readonly IServiceScopeFactory? scopes;
    readonly OrchestratorOptions options;
    readonly OrchestratorLog log;
    int inFlight;

    public Orchestrator(IRouteTable routes, IServiceProvider? services = null, OrchestratorOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(routes);
        this.routes = routes;
        this.services = services ?? EmptyServiceProvider.Instance;
        this.options = options ?? new OrchestratorOptions();
        scopes = this.services.GetService(typeof(IServiceScopeFactory)) as IServiceScopeFactory;
        var loggers = this.services.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
        log = new OrchestratorLog(loggers is null ? NullLogger.Instance : loggers.CreateLogger<Orchestrator>(), this.options.Time);
    }

    public ValueTask HandleAsync(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken = default)
    {
        if (TryEnter()) return RunAsync(request, response, cancellationToken);
        WriteBusy(request, response);
        return ValueTask.CompletedTask;
    }

    public async ValueTask<string> HandleAsync(string request, CancellationToken cancellationToken = default)
    {
        var response = new ArrayBufferWriter<byte>();
        await HandleAsync(Encoding.UTF8.GetBytes(request), response, cancellationToken).ConfigureAwait(false);
        return Encoding.UTF8.GetString(response.WrittenSpan);
    }

    internal bool TryEnter()
    {
        if (Interlocked.Increment(ref inFlight) <= options.MaxConcurrentCalls) return true;
        Interlocked.Decrement(ref inFlight);
        return false;
    }

    internal static void WriteBusy(ReadOnlyMemory<byte> request, IBufferWriter<byte> response)
    {
        RequestReader.TryRead(request, out var id, out _, out _, out _);
        WriteError(response, id, MaestraErrorCodes.Busy, "Too many concurrent calls.");
    }

    internal async ValueTask RunAsync(ReadOnlyMemory<byte> request, IBufferWriter<byte> response, CancellationToken cancellationToken)
    {
        long? id = null;
        string? route = null;
        long? started = null;
        try
        {
            var valid = RequestReader.TryRead(request, out id, out route, out var payload, out var error);
            if (request.Length > options.MaxMessageBytes)
            {
                WriteError(response, id, MaestraErrorCodes.BadRequest, "Message too large.");
                log.RequestRejected("Message too large.");
                return;
            }
            if (!valid)
            {
                WriteError(response, id, MaestraErrorCodes.BadRequest, error!);
                log.RequestRejected(error!);
                return;
            }
            if (!routes.TryMatch(route!, out var handler, out var values))
            {
                WriteError(response, id, MaestraErrorCodes.NotFound, $"No cue matches route '{route}'.");
                log.RouteNotFound(route!);
                return;
            }
            started = log.Now;
            var data = new ArrayBufferWriter<byte>();
            await using (var scope = scopes?.CreateAsyncScope())
            await using (var writer = new Utf8JsonWriter(data))
            {
                await handler(new CueCall(values, payload, writer, scope?.ServiceProvider ?? services, cancellationToken)).ConfigureAwait(false);
            }
            if (data.WrittenCount > options.MaxMessageBytes - EnvelopeBytes)
            {
                WriteError(response, id, MaestraErrorCodes.Internal, "Response too large.");
                log.ResponseTooLarge(route!);
                return;
            }
            WriteSuccess(response, id, data.WrittenSpan);
        }
        catch (Exception e)
        {
            var code = CodeFor(e);
            WriteError(response, id, code, e.Message);
            if (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                log.CueFailed(route!, code, e is MaestraException { QuotesPayload: true } ? null : e);
            }
        }
        finally
        {
            Interlocked.Decrement(ref inFlight);
            if (started is { } start && !cancellationToken.IsCancellationRequested) log.CueFinished(route!, start);
        }
    }

    string CodeFor(Exception exception)
    {
        if (exception is MaestraException known) return known.Code;
        try
        {
            return options.ErrorCode?.Invoke(exception) ?? MaestraErrorCodes.Internal;
        }
        catch (Exception)
        {
            return MaestraErrorCodes.Internal;
        }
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
