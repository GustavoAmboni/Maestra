using System.Text;

namespace Maestro.Generator;

static class Emitter
{
    const string Resolver = "global::System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver";
    const string TypeInfo = "global::System.Text.Json.Serialization.Metadata.JsonTypeInfo";
    const string Runtime = "global::Maestro.CueRuntime";

    sealed record Entry(int Index, string Section, EquatableArray<string> ConstructorParameters, CueModel Cue);

    public static string Emit(IReadOnlyList<SectionModel> sections)
    {
        var entries = sections
            .SelectMany(s => s.Cues.Select(c => (s, c)))
            .Select((pair, index) => new Entry(index, pair.s.Type, pair.s.ConstructorParameters, pair.c))
            .ToList();
        var jsonTypes = new List<string>();
        foreach (var entry in entries)
        {
            foreach (var parameter in entry.Cue.Parameters.Where(p => p.Source == ParameterSource.Payload))
            {
                if (!jsonTypes.Contains(parameter.Type)) jsonTypes.Add(parameter.Type);
            }
            if (entry.Cue.ResultType is { } result && !jsonTypes.Contains(result)) jsonTypes.Add(result);
        }
        var maxSegments = entries.Max(e => e.Cue.Template.Segments.Length);

        var b = new StringBuilder();
        b.AppendLine("#nullable enable");
        b.AppendLine();
        b.AppendLine("namespace Maestro.Generated");
        b.AppendLine("{");
        b.AppendLine("    internal static class MaestroRoutes");
        b.AppendLine("    {");
        b.AppendLine($"        public static global::Maestro.IRouteTable Create({Resolver} json) => new Table(json);");
        b.AppendLine();
        b.AppendLine("        private sealed class Table : global::Maestro.IRouteTable");
        b.AppendLine("        {");
        for (var i = 0; i < jsonTypes.Count; i++)
        {
            b.AppendLine($"            private readonly {TypeInfo}<{jsonTypes[i]}> json{i};");
        }
        foreach (var entry in entries)
        {
            b.AppendLine($"            private readonly global::Maestro.CueHandler cue{entry.Index};");
        }
        b.AppendLine();
        b.AppendLine($"            public Table({Resolver} json)");
        b.AppendLine("            {");
        b.AppendLine("                var options = new global::System.Text.Json.JsonSerializerOptions(global::System.Text.Json.JsonSerializerDefaults.Web) { TypeInfoResolver = json };");
        for (var i = 0; i < jsonTypes.Count; i++)
        {
            b.AppendLine($"                json{i} = {Runtime}.TypeInfo<{jsonTypes[i]}>(json, options);");
        }
        foreach (var entry in entries)
        {
            b.AppendLine($"                cue{entry.Index} = Cue{entry.Index};");
        }
        b.AppendLine("            }");
        b.AppendLine();
        EmitTryMatch(b, entries, maxSegments);
        foreach (var entry in entries)
        {
            b.AppendLine();
            EmitHandler(b, entry, jsonTypes);
        }
        b.AppendLine("        }");
        b.AppendLine("    }");
        b.AppendLine("}");
        return b.ToString();
    }

    static void EmitTryMatch(StringBuilder b, List<Entry> entries, int maxSegments)
    {
        b.AppendLine("            public bool TryMatch(string route, [global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out global::Maestro.CueHandler? handler, out global::Maestro.RouteValues values)");
        b.AppendLine("            {");
        b.AppendLine($"                global::System.Span<global::System.Range> s = stackalloc global::System.Range[{maxSegments}];");
        b.AppendLine($"                switch ({Runtime}.Split(route, s))");
        b.AppendLine("                {");
        foreach (var bucket in entries.GroupBy(e => e.Cue.Template.Segments.Length).OrderBy(g => g.Key))
        {
            b.AppendLine($"                    case {bucket.Key}:");
            var ordered = bucket.OrderBy(e => e.Cue.Template.SortKey, StringComparer.Ordinal).ThenBy(e => e.Index).ToList();
            var endsUnconditionally = false;
            foreach (var entry in ordered)
            {
                var segments = entry.Cue.Template.Segments;
                var conditions = Enumerable.Range(0, segments.Length)
                    .Where(i => !segments[i].IsParameter)
                    .Select(i => $"{Runtime}.Is(route, s[{i}], \"{segments[i].Text}\")")
                    .ToList();
                var parameterSlots = Enumerable.Range(0, segments.Length).Where(i => segments[i].IsParameter).Select(i => $"s[{i}]").ToList();
                var values = parameterSlots.Count == 0
                    ? "global::Maestro.RouteValues.Empty"
                    : $"new global::Maestro.RouteValues(route, new global::System.Range[] {{ {string.Join(", ", parameterSlots)} }})";
                var indent = "                        ";
                if (conditions.Count > 0)
                {
                    b.AppendLine($"{indent}if ({string.Join(" && ", conditions)})");
                }
                else
                {
                    endsUnconditionally = true;
                }
                b.AppendLine($"{indent}{{");
                b.AppendLine($"{indent}    handler = cue{entry.Index};");
                b.AppendLine($"{indent}    values = {values};");
                b.AppendLine($"{indent}    return true;");
                b.AppendLine($"{indent}}}");
            }
            if (!endsUnconditionally) b.AppendLine("                        break;");
        }
        b.AppendLine("                }");
        b.AppendLine("                handler = null;");
        b.AppendLine("                values = default;");
        b.AppendLine("                return false;");
        b.AppendLine("            }");
    }

    static void EmitHandler(StringBuilder b, Entry entry, List<string> jsonTypes)
    {
        var cue = entry.Cue;
        var asyncModifier = cue.IsAsync ? "async " : "";
        b.AppendLine($"            private {asyncModifier}global::System.Threading.Tasks.ValueTask Cue{entry.Index}(global::Maestro.CueCall call)");
        b.AppendLine("            {");
        for (var i = 0; i < cue.Parameters.Length; i++)
        {
            var p = cue.Parameters[i];
            var value = p.Source == ParameterSource.Payload
                ? $"{Runtime}.ReadPayload(call.Payload, json{jsonTypes.IndexOf(p.Type)}, \"{p.Name}\", {(p.AllowNull ? "true" : "false")}){(p.AllowNull ? "" : "!")}"
                : p.RouteKind switch
                {
                    RouteKind.String => $"call.Values[{p.RouteIndex}].ToString()",
                    RouteKind.Enum => $"{Runtime}.ParseEnum<{p.Type}>(call.Values[{p.RouteIndex}], \"{p.Name}\")",
                    _ => $"{Runtime}.Parse<{p.Type}>(call.Values[{p.RouteIndex}], \"{p.Name}\")",
                };
            b.AppendLine($"                var arg{i} = {value};");
        }
        var services = string.Join(", ", entry.ConstructorParameters.Select(t => $"{Runtime}.Service<{t}>(call.Services)"));
        b.AppendLine($"                var section = new {entry.Section}({services});");
        var arguments = string.Join(", ", Enumerable.Range(0, cue.Parameters.Length).Select(i => $"arg{i}"));
        var invocation = $"section.{cue.Method}({arguments})";
        if (cue.IsAsync) invocation = $"await {invocation}.ConfigureAwait(false)";
        if (cue.ResultType is null)
        {
            b.AppendLine($"                {invocation};");
            b.AppendLine("                call.Data.WriteNullValue();");
        }
        else
        {
            b.AppendLine($"                var result = {invocation};");
            b.AppendLine($"                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json{jsonTypes.IndexOf(cue.ResultType)});");
        }
        if (!cue.IsAsync) b.AppendLine("                return default;");
        b.AppendLine("            }");
    }
}
