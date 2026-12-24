using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Maestra;

[EditorBrowsable(EditorBrowsableState.Never)]
public static class CueRuntime
{
    public static int Split(string route, Span<Range> segments)
    {
        var start = 0;
        var end = route.Length;
        if (end > start && route[start] == '/') start++;
        if (end > start && route[end - 1] == '/') end--;
        if (end == start) return -1;
        var count = 0;
        var segmentStart = start;
        for (var i = start; i <= end; i++)
        {
            if (i < end && route[i] != '/') continue;
            if (i == segmentStart || count == segments.Length) return -1;
            segments[count++] = segmentStart..i;
            segmentStart = i + 1;
        }
        return count;
    }

    public static bool Is(string route, Range segment, string literal) =>
        route.AsSpan()[segment].Equals(literal, StringComparison.OrdinalIgnoreCase);

    public static T Parse<T>(ReadOnlySpan<char> value, string name) where T : ISpanParsable<T> =>
        T.TryParse(value, CultureInfo.InvariantCulture, out var result) ? result : throw InvalidRouteValue<T>(value, name);

    public static T ParseEnum<T>(ReadOnlySpan<char> value, string name) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var result) && Enum.IsDefined(result) ? result : throw InvalidRouteValue<T>(value, name);

    public static T? ReadPayload<T>(ReadOnlyMemory<byte> payload, JsonTypeInfo<T> typeInfo, string name, bool allowNull)
    {
        if (payload.IsEmpty)
        {
            return allowNull ? default : throw MissingPayload(name);
        }
        T? value;
        try
        {
            value = JsonSerializer.Deserialize(payload.Span, typeInfo);
        }
        catch (JsonException e)
        {
            throw new MaestraException(MaestraErrorCodes.BadRequest, $"Invalid payload for '{name}': {e.Message}");
        }
        return value is null && !allowNull ? throw MissingPayload(name) : value;
    }

    public static T Service<T>(IServiceProvider services) where T : notnull =>
        services.GetService(typeof(T)) is T service
            ? service
            : throw new MaestraException(MaestraErrorCodes.Internal, $"No service registered for {typeof(T).Name}.");

    public static JsonSerializerOptions JsonOptions(IJsonTypeInfoResolver json)
    {
        if (json is not JsonSerializerContext context)
        {
            return new JsonSerializerOptions(JsonSerializerDefaults.Web) { TypeInfoResolver = json };
        }
        var options = new JsonSerializerOptions(context.Options) { TypeInfoResolver = json, PropertyNameCaseInsensitive = true };
        options.PropertyNamingPolicy ??= JsonNamingPolicy.CamelCase;
        options.NumberHandling |= JsonNumberHandling.AllowReadingFromString;
        return options;
    }

    public static JsonTypeInfo<T> TypeInfo<T>(IJsonTypeInfoResolver json, JsonSerializerOptions options) =>
        json.GetTypeInfo(typeof(T), options) as JsonTypeInfo<T>
            ?? throw new InvalidOperationException($"The JSON context passed to MaestraRoutes.Create has no metadata for {typeof(T).Name}.");

    static MaestraException InvalidRouteValue<T>(ReadOnlySpan<char> value, string name) =>
        new(MaestraErrorCodes.BadRequest, $"Route value '{value}' is not a valid {typeof(T).Name} for '{name}'.");

    static MaestraException MissingPayload(string name) =>
        new(MaestraErrorCodes.BadRequest, $"Missing payload for '{name}'.");
}
