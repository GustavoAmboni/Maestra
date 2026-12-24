using Microsoft.CodeAnalysis;

namespace Maestra.Generator;

static class Diagnostics
{
    const string Category = "Maestra";

    public static readonly DiagnosticDescriptor DuplicateRoute = Error("MAESTRA001", "Duplicate route", "Route '{0}' on {1} duplicates route '{2}' on {3}");
    public static readonly DiagnosticDescriptor UnboundRouteParameter = Error("MAESTRA002", "Route parameter without a method parameter", "Route '{0}' has parameter '{{{1}}}' but {2} has no parameter named '{1}'");
    public static readonly DiagnosticDescriptor AmbiguousPayload = Error("MAESTRA003", "More than one payload parameter", "{0} has more than one parameter that is not in route '{1}': {2}");
    public static readonly DiagnosticDescriptor UnsupportedRouteType = Error("MAESTRA004", "Unsupported route parameter type", "Parameter '{0}' of {1} has type {2}, which cannot be read from a route; use string, an enum or a type that implements ISpanParsable<T>");
    public static readonly DiagnosticDescriptor InvalidCueMethod = Error("MAESTRA005", "Invalid cue method", "{0} must be a public, non-static, non-generic method without ref, out or in parameters, and must not be async void or return IAsyncEnumerable<T>, to use [Cue]");
    public static readonly DiagnosticDescriptor CueOutsideSection = Error("MAESTRA006", "Cue outside a section", "{0} has [Cue] but its class {1} has no [Maestra] attribute");
    public static readonly DiagnosticDescriptor InvalidTemplate = Error("MAESTRA007", "Invalid route template", "Route '{0}' on {1} is invalid: {2}");
    public static readonly DiagnosticDescriptor MissingJsonType = Error("MAESTRA008", "Type missing from JSON context", "Type {0} is used by route '{1}' but no JsonSerializerContext in this project declares [JsonSerializable(typeof({0}))]");
    public static readonly DiagnosticDescriptor InvalidSection = Error("MAESTRA009", "Invalid section", "{0} must be a public or internal, non-abstract, non-generic class with exactly one public constructor to use [Maestra]");

    static DiagnosticDescriptor Error(string id, string title, string message) =>
        new(id, title, message, Category, DiagnosticSeverity.Error, isEnabledByDefault: true);
}
