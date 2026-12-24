using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Maestra.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class MaestraGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sections = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Maestra.MaestraAttribute",
            static (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax,
            static (ctx, _) => SectionReader.Read((INamedTypeSymbol)ctx.TargetSymbol)).Collect();

        var strayCues = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Maestra.CueAttribute",
            static (node, _) => node is MethodDeclarationSyntax or AccessorDeclarationSyntax,
            static (ctx, _) => StrayCue((IMethodSymbol)ctx.TargetSymbol)).Where(static d => d is not null).Collect();

        var jsonTypes = context.SyntaxProvider.ForAttributeWithMetadataName(
            "System.Text.Json.Serialization.JsonSerializableAttribute",
            static (node, _) => node is ClassDeclarationSyntax,
            static (ctx, _) => new EquatableArray<string>(ctx.Attributes
                .Select(a => a.ConstructorArguments.Length == 1 ? a.ConstructorArguments[0].Value as ITypeSymbol : null)
                .Where(t => t is not null)
                .Select(t => t!.ToDisplayString(SectionReader.TypeFormat))
                .ToImmutableArray())).Collect();

        context.RegisterSourceOutput(sections.Combine(strayCues).Combine(jsonTypes), static (spc, input) =>
        {
            var ((sectionList, stray), json) = input;
            var errors = Validate(sectionList, stray!, json);
            foreach (var diagnostic in errors) spc.ReportDiagnostic(diagnostic);
            if (errors.Count == 0 && sectionList.Any(s => s.Cues.Length > 0))
            {
                spc.AddSource("MaestraRoutes.g.cs", Emitter.Emit(sectionList.OrderBy(s => s.Type, StringComparer.Ordinal).ToList()));
            }
        });
    }

    static DiagnosticInfo? StrayCue(IMethodSymbol method)
    {
        var type = method.ContainingType;
        var isSection = type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString(SectionReader.TypeFormat) == "global::Maestra.MaestraAttribute");
        return isSection ? null : SectionReader.Info("MAESTRA006", method.Locations.FirstOrDefault(), $"{type.ToDisplayString()}.{method.Name}", type.ToDisplayString());
    }

    static List<Diagnostic> Validate(ImmutableArray<SectionModel> sections, ImmutableArray<DiagnosticInfo> stray, ImmutableArray<EquatableArray<string>> json)
    {
        var descriptors = new Dictionary<string, DiagnosticDescriptor>
        {
            ["MAESTRA001"] = Diagnostics.DuplicateRoute,
            ["MAESTRA002"] = Diagnostics.UnboundRouteParameter,
            ["MAESTRA003"] = Diagnostics.AmbiguousPayload,
            ["MAESTRA004"] = Diagnostics.UnsupportedRouteType,
            ["MAESTRA005"] = Diagnostics.InvalidCueMethod,
            ["MAESTRA006"] = Diagnostics.CueOutsideSection,
            ["MAESTRA007"] = Diagnostics.InvalidTemplate,
            ["MAESTRA008"] = Diagnostics.MissingJsonType,
            ["MAESTRA009"] = Diagnostics.InvalidSection,
        };
        var result = new List<Diagnostic>();
        foreach (var info in sections.SelectMany(s => s.Diagnostics).Concat(stray))
        {
            result.Add(info.ToDiagnostic(descriptors[info.Id]));
        }
        var seen = new Dictionary<string, (CueModel Cue, string Section)>();
        var declared = new HashSet<string>(json.SelectMany(j => j));
        foreach (var section in sections.OrderBy(s => s.Type, StringComparer.Ordinal))
        {
            var sectionName = section.Type.Replace("global::", "");
            foreach (var cue in section.Cues)
            {
                if (seen.TryGetValue(cue.Template.Shape, out var first))
                {
                    result.Add(Diagnostic.Create(Diagnostics.DuplicateRoute, cue.Location?.ToLocation(), cue.Template.Text, $"{sectionName}.{cue.Method}", first.Cue.Template.Text, $"{first.Section}.{first.Cue.Method}"));
                }
                else
                {
                    seen.Add(cue.Template.Shape, (cue, sectionName));
                }
                var jsonTypes = cue.Parameters.Where(p => p.Source == ParameterSource.Payload).Select(p => p.Type);
                if (cue.ResultType is not null) jsonTypes = jsonTypes.Append(cue.ResultType);
                foreach (var type in jsonTypes.Where(t => !declared.Contains(t.JsonKey)))
                {
                    result.Add(Diagnostic.Create(Diagnostics.MissingJsonType, cue.Location?.ToLocation(), type.JsonKey.Replace("global::", ""), cue.Template.Text));
                }
            }
        }
        return result;
    }
}
