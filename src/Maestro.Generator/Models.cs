using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Maestro.Generator;

enum RouteKind
{
    String,
    Enum,
    Parsable,
}

enum ParameterSource
{
    Route,
    Payload,
    CancellationToken,
}

sealed record LocationInfo(string Path, TextSpan Span, LinePositionSpan LineSpan)
{
    public Location ToLocation() => Location.Create(Path, Span, LineSpan);

    public static LocationInfo? From(Location? location) =>
        location?.SourceTree is null ? null : new LocationInfo(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);
}

sealed record DiagnosticInfo(string Id, LocationInfo? Location, EquatableArray<string> Arguments)
{
    public Diagnostic ToDiagnostic(DiagnosticDescriptor descriptor) =>
        Diagnostic.Create(descriptor, Location?.ToLocation(), Arguments.Select(a => (object)a).ToArray());
}

sealed record TypeModel(string Name, string JsonKey);

sealed record ParameterModel(string Name, TypeModel Type, ParameterSource Source, RouteKind RouteKind, int RouteIndex, bool AllowNull);

sealed record CueModel(
    string Method,
    RouteTemplate Template,
    EquatableArray<ParameterModel> Parameters,
    TypeModel? ResultType,
    bool IsAsync,
    LocationInfo? Location);

sealed record SectionModel(
    string Type,
    string Using,
    EquatableArray<string> ConstructorParameters,
    EquatableArray<CueModel> Cues,
    EquatableArray<DiagnosticInfo> Diagnostics);
