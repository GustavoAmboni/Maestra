namespace Maestra.Generator.Tests;

public class EmitTests
{
    [Fact]
    public void Output_matches_the_expected_route_table()
    {
        var (_, sources, _) = GeneratorHarness.Run(Fixtures.Sections);

        Assert.Equal(GeneratorHarness.Normalize(Expected), GeneratorHarness.Normalize(Assert.Single(sources)));
    }

    [Fact]
    public void Output_compiles_without_errors()
    {
        var (_, _, output) = GeneratorHarness.Run(Fixtures.Sections);
        var generated = output.SyntaxTrees.Last();

        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error && d.Location.SourceTree == generated));
    }

    [Theory]
    [InlineData("""[Maestra] public record A { [Cue("x")] public User X() => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x")] public User @event() => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x")] public async Task<User> await() => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue(@"a""b\c")] public User X() => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x"), Obsolete] public User X() => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x"), Obsolete("old")] public User X() => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x")] public List<string?> X(Dictionary<string, string?> values) => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x")] public Task<List<string?>?> X(Dictionary<string, string?>? values) => null!; }""")]
    [InlineData("""[Maestra] public class A { [Cue("x")] public int? X(int? value) => null; }""")]
    public void Unusual_sections_compile_without_warnings(string section)
    {
        const string json = """
            [JsonSerializable(typeof(List<string>))]
            [JsonSerializable(typeof(Dictionary<string, string>))]
            [JsonSerializable(typeof(int?))]
            public partial class MoreJson : JsonSerializerContext;

            """;

        var (diagnostics, sources, output) = GeneratorHarness.Run(Fixtures.Usings + Fixtures.Json + json + section);
        var generated = output.SyntaxTrees.Last();

        Assert.Empty(diagnostics);
        Assert.Single(sources);
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning && d.Location.SourceTree == generated));
    }

    const string Expected = """
#nullable enable
#pragma warning disable CS0612, CS0618

namespace Maestra.Generated
{
    internal static class MaestraRoutes
    {
        public static global::Maestra.IRouteTable Create(global::System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver json) => new Table(json);

        private sealed class Table : global::Maestra.IRouteTable
        {
            private readonly global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<int> json0;
            private readonly global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<global::System.Collections.Generic.IEnumerable<global::Maestra.Tests.Sections.User>> json1;
            private readonly global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<global::Maestra.Tests.Sections.User> json2;
            private readonly global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<global::Maestra.Tests.Sections.UpdateUser> json3;
            private readonly global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<string> json4;
            private readonly global::Maestra.CueHandler cue0;
            private readonly global::Maestra.CueHandler cue1;
            private readonly global::Maestra.CueHandler cue2;
            private readonly global::Maestra.CueHandler cue3;
            private readonly global::Maestra.CueHandler cue4;
            private readonly global::Maestra.CueHandler cue5;
            private readonly global::Maestra.CueHandler cue6;
            private readonly global::Maestra.CueHandler cue7;
            private readonly global::Maestra.CueHandler cue8;

            public Table(global::System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver json)
            {
                var options = global::Maestra.CueRuntime.JsonOptions(json);
                json0 = global::Maestra.CueRuntime.TypeInfo<int>(json, options);
                json1 = global::Maestra.CueRuntime.TypeInfo<global::System.Collections.Generic.IEnumerable<global::Maestra.Tests.Sections.User>>(json, options);
                json2 = global::Maestra.CueRuntime.TypeInfo<global::Maestra.Tests.Sections.User>(json, options);
                json3 = global::Maestra.CueRuntime.TypeInfo<global::Maestra.Tests.Sections.UpdateUser>(json, options);
                json4 = global::Maestra.CueRuntime.TypeInfo<string>(json, options);
                cue0 = Cue0;
                cue1 = Cue1;
                cue2 = Cue2;
                cue3 = Cue3;
                cue4 = Cue4;
                cue5 = Cue5;
                cue6 = Cue6;
                cue7 = Cue7;
                cue8 = Cue8;
            }

            public bool TryMatch(string route, [global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out global::Maestra.CueHandler? handler, out global::Maestra.RouteValues values)
            {
                global::System.Span<global::System.Range> s = stackalloc global::System.Range[4];
                switch (global::Maestra.CueRuntime.Split(route, s))
                {
                    case 1:
                        if (global::Maestra.CueRuntime.Is(route, s[0], "ping"))
                        {
                            handler = cue6;
                            values = global::Maestra.RouteValues.Empty;
                            return true;
                        }
                        if (global::Maestra.CueRuntime.Is(route, s[0], "boom"))
                        {
                            handler = cue7;
                            values = global::Maestra.RouteValues.Empty;
                            return true;
                        }
                        break;
                    case 2:
                        if (global::Maestra.CueRuntime.Is(route, s[0], "counter") && global::Maestra.CueRuntime.Is(route, s[1], "next"))
                        {
                            handler = cue0;
                            values = global::Maestra.RouteValues.Empty;
                            return true;
                        }
                        if (global::Maestra.CueRuntime.Is(route, s[0], "fetch") && global::Maestra.CueRuntime.Is(route, s[1], "users"))
                        {
                            handler = cue1;
                            values = global::Maestra.RouteValues.Empty;
                            return true;
                        }
                        break;
                    case 3:
                        if (global::Maestra.CueRuntime.Is(route, s[0], "fetch") && global::Maestra.CueRuntime.Is(route, s[1], "user") && global::Maestra.CueRuntime.Is(route, s[2], "me"))
                        {
                            handler = cue3;
                            values = global::Maestra.RouteValues.Empty;
                            return true;
                        }
                        if (global::Maestra.CueRuntime.Is(route, s[0], "fetch") && global::Maestra.CueRuntime.Is(route, s[1], "user"))
                        {
                            handler = cue2;
                            values = new global::Maestra.RouteValues(route, new global::System.Range[] { s[2] });
                            return true;
                        }
                        if (global::Maestra.CueRuntime.Is(route, s[0], "update") && global::Maestra.CueRuntime.Is(route, s[1], "user"))
                        {
                            handler = cue4;
                            values = new global::Maestra.RouteValues(route, new global::System.Range[] { s[2] });
                            return true;
                        }
                        if (global::Maestra.CueRuntime.Is(route, s[0], "async") && global::Maestra.CueRuntime.Is(route, s[1], "user"))
                        {
                            handler = cue5;
                            values = new global::Maestra.RouteValues(route, new global::System.Range[] { s[2] });
                            return true;
                        }
                        break;
                    case 4:
                        if (global::Maestra.CueRuntime.Is(route, s[0], "echo"))
                        {
                            handler = cue8;
                            values = new global::Maestra.RouteValues(route, new global::System.Range[] { s[1], s[2], s[3] });
                            return true;
                        }
                        break;
                }
                handler = null;
                values = default;
                return false;
            }

            private global::System.Threading.Tasks.ValueTask Cue0(global::Maestra.CueCall call)
            {
                var section = new global::Maestra.Tests.Sections.CounterSection(global::Maestra.CueRuntime.Service<global::Maestra.Tests.Sections.ICounter>(call.Services));
                var result = section.@Next();
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json0);
                return default;
            }

            private global::System.Threading.Tasks.ValueTask Cue1(global::Maestra.CueCall call)
            {
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = section.@GetAll();
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json1);
                return default;
            }

            private global::System.Threading.Tasks.ValueTask Cue2(global::Maestra.CueCall call)
            {
                var arg0 = global::Maestra.CueRuntime.Parse<int>(call.Values[0], "id");
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = section.@GetById(arg0);
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json2);
                return default;
            }

            private global::System.Threading.Tasks.ValueTask Cue3(global::Maestra.CueCall call)
            {
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = section.@Me();
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json2);
                return default;
            }

            private global::System.Threading.Tasks.ValueTask Cue4(global::Maestra.CueCall call)
            {
                var arg0 = global::Maestra.CueRuntime.Parse<int>(call.Values[0], "id");
                var arg1 = global::Maestra.CueRuntime.ReadPayload(call.Payload, json3, "changes", false)!;
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = section.@Update(arg0, arg1);
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json2);
                return default;
            }

            private async global::System.Threading.Tasks.ValueTask Cue5(global::Maestra.CueCall call)
            {
                var arg0 = global::Maestra.CueRuntime.Parse<int>(call.Values[0], "id");
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = await section.@GetAsync(arg0).ConfigureAwait(false);
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json2);
            }

            private global::System.Threading.Tasks.ValueTask Cue6(global::Maestra.CueCall call)
            {
                var section = new global::Maestra.Tests.Sections.UsersSection();
                section.@Ping();
                call.Data.WriteNullValue();
                return default;
            }

            private global::System.Threading.Tasks.ValueTask Cue7(global::Maestra.CueCall call)
            {
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = section.@Boom();
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json2);
                return default;
            }

            private global::System.Threading.Tasks.ValueTask Cue8(global::Maestra.CueCall call)
            {
                var arg0 = call.Values[0].ToString();
                var arg1 = global::Maestra.CueRuntime.ParseEnum<global::Maestra.Tests.Sections.Tone>(call.Values[1], "tone");
                var arg2 = global::Maestra.CueRuntime.Parse<global::System.Guid>(call.Values[2], "key");
                var section = new global::Maestra.Tests.Sections.UsersSection();
                var result = section.@Echo(arg0, arg1, arg2);
                global::System.Text.Json.JsonSerializer.Serialize(call.Data, result!, json4);
                return default;
            }
        }
    }
}
""";
}
