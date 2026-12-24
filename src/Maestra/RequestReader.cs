using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Maestra;

static class RequestReader
{
    public static bool TryRead(
        ReadOnlyMemory<byte> request,
        out long? id,
        [NotNullWhen(true)] out string? route,
        out ReadOnlyMemory<byte> payload,
        [NotNullWhen(false)] out string? error)
    {
        id = null;
        route = null;
        payload = ReadOnlyMemory<byte>.Empty;
        error = null;
        try
        {
            var reader = new Utf8JsonReader(request.Span);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                error = "Malformed request.";
                return false;
            }
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                if (reader.ValueTextEquals("id"u8))
                {
                    reader.Read();
                    id = reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var value) ? value : null;
                    reader.Skip();
                }
                else if (reader.ValueTextEquals("route"u8))
                {
                    reader.Read();
                    route = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                    reader.Skip();
                }
                else if (reader.ValueTextEquals("payload"u8))
                {
                    reader.Read();
                    var start = (int)reader.TokenStartIndex;
                    reader.Skip();
                    payload = request[start..(int)reader.BytesConsumed];
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }
            if (reader.TokenType != JsonTokenType.EndObject)
            {
                error = "Malformed request.";
                return false;
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            error = "Malformed request.";
            return false;
        }
        if (route is null)
        {
            error = "Missing route.";
            return false;
        }
        return true;
    }
}
