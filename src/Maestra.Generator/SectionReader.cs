using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Maestra.Generator;

static class SectionReader
{
    public static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat;

    static readonly SymbolDisplayFormat NullableTypeFormat = TypeFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static SectionModel Read(INamedTypeSymbol type)
    {
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var typeName = type.ToDisplayString(TypeFormat);
        var publicConstructors = type.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public).ToList();
        if (type.IsAbstract || type.IsGenericType || publicConstructors.Count != 1 || !IsReachable(type))
        {
            diagnostics.Add(Info("MAESTRA009", type.Locations.FirstOrDefault(), typeName));
        }
        var constructorParameters = publicConstructors.Count == 1
            ? publicConstructors[0].Parameters.Select(p => ModelOf(p.Type).Name).ToImmutableArray()
            : ImmutableArray<string>.Empty;
        var cues = ImmutableArray.CreateBuilder<CueModel>();
        foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
        {
            var cue = method.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString(TypeFormat) == "global::Maestra.CueAttribute");
            if (cue is null) continue;
            var model = ReadCue(method, cue, typeName, diagnostics);
            if (model is not null) cues.Add(model);
        }
        return new SectionModel(
            typeName,
            UsingOf(type),
            new EquatableArray<string>(constructorParameters),
            new EquatableArray<CueModel>(cues.ToImmutable()),
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    public static DiagnosticInfo Info(string id, Location? location, params string[] arguments) =>
        new(id, LocationInfo.From(location), new EquatableArray<string>(arguments.ToImmutableArray()));

    static TypeModel ModelOf(ITypeSymbol type) =>
        new(type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(NullableTypeFormat), type.ToDisplayString(TypeFormat));

    static string UsingOf(INamedTypeSymbol type)
    {
        var interfaces = type.AllInterfaces.Select(i => i.ToDisplayString(TypeFormat)).ToList();
        if (interfaces.Contains("global::System.IAsyncDisposable")) return "await using ";
        return interfaces.Contains("global::System.IDisposable") ? "using " : "";
    }

    static bool IsCallable(IMethodSymbol method) =>
        method.MethodKind == MethodKind.Ordinary
        && !method.IsStatic
        && !method.IsGenericMethod
        && method.DeclaredAccessibility == Accessibility.Public
        && method.Parameters.All(p => p.RefKind == RefKind.None)
        && !(method.IsAsync && method.ReturnsVoid)
        && method.ReturnType.OriginalDefinition.ToDisplayString(TypeFormat) != "global::System.Collections.Generic.IAsyncEnumerable<T>";

    static bool IsReachable(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal || current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal)) return false;
        }
        return true;
    }

    static CueModel? ReadCue(IMethodSymbol method, AttributeData cue, string typeName, ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        var location = method.Locations.FirstOrDefault();
        var methodName = $"{typeName.Replace("global::", "")}.{method.Name}";
        var text = cue.ConstructorArguments.Length == 1 ? cue.ConstructorArguments[0].Value as string ?? "" : "";
        if (!IsCallable(method))
        {
            diagnostics.Add(Info("MAESTRA005", location, methodName));
            return null;
        }
        if (!RouteTemplate.TryParse(text, out var template, out var error))
        {
            diagnostics.Add(Info("MAESTRA007", location, text, methodName, error!));
            return null;
        }
        var routeNames = template!.Segments.Where(s => s.IsParameter).Select(s => s.Text).ToList();
        var valid = true;
        foreach (var name in routeNames)
        {
            if (!method.Parameters.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                diagnostics.Add(Info("MAESTRA002", location, text, name, methodName));
                valid = false;
            }
        }
        var parameters = ImmutableArray.CreateBuilder<ParameterModel>();
        var payloads = new List<string>();
        foreach (var parameter in method.Parameters)
        {
            var parameterType = ModelOf(parameter.Type);
            var routeIndex = routeNames.FindIndex(n => string.Equals(n, parameter.Name, StringComparison.OrdinalIgnoreCase));
            if (routeIndex < 0 && parameterType.JsonKey == "global::System.Threading.CancellationToken")
            {
                parameters.Add(new ParameterModel(parameter.Name, parameterType, ParameterSource.CancellationToken, RouteKind.String, -1, false));
                continue;
            }
            if (routeIndex < 0)
            {
                payloads.Add(parameter.Name);
                var allowNull = parameter.NullableAnnotation == NullableAnnotation.Annotated;
                parameters.Add(new ParameterModel(parameter.Name, parameterType, ParameterSource.Payload, RouteKind.String, -1, allowNull));
                continue;
            }
            var kind = RouteKindOf(parameter.Type);
            if (kind is null)
            {
                diagnostics.Add(Info("MAESTRA004", location, parameter.Name, methodName, parameterType.JsonKey));
                valid = false;
                continue;
            }
            parameters.Add(new ParameterModel(parameter.Name, parameterType, ParameterSource.Route, kind.Value, routeIndex, false));
        }
        if (payloads.Count > 1)
        {
            diagnostics.Add(Info("MAESTRA003", location, methodName, text, string.Join(", ", payloads)));
            valid = false;
        }
        if (!valid) return null;
        var (resultType, isAsync) = ResultOf(method.ReturnType);
        return new CueModel(method.Name, template, new EquatableArray<ParameterModel>(parameters.ToImmutable()), resultType, isAsync, LocationInfo.From(location));
    }

    static RouteKind? RouteKindOf(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String) return RouteKind.String;
        if (type.TypeKind == TypeKind.Enum) return RouteKind.Enum;
        var parsable = type.AllInterfaces.Any(i =>
            i.OriginalDefinition.ToDisplayString(TypeFormat) == "global::System.ISpanParsable<TSelf>"
            && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], type));
        return parsable ? RouteKind.Parsable : null;
    }

    static (TypeModel? ResultType, bool IsAsync) ResultOf(ITypeSymbol returnType)
    {
        if (returnType.SpecialType == SpecialType.System_Void) return (null, false);
        var definition = returnType.OriginalDefinition.ToDisplayString(TypeFormat);
        if (definition is "global::System.Threading.Tasks.Task" or "global::System.Threading.Tasks.ValueTask") return (null, true);
        if (definition is "global::System.Threading.Tasks.Task<TResult>" or "global::System.Threading.Tasks.ValueTask<TResult>")
        {
            return (ModelOf(((INamedTypeSymbol)returnType).TypeArguments[0]), true);
        }
        return (ModelOf(returnType), false);
    }
}
