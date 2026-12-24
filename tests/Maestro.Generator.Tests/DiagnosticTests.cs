using Microsoft.CodeAnalysis;

namespace Maestro.Generator.Tests;

public class DiagnosticTests
{
    static Diagnostic Single(string id, string source)
    {
        var (diagnostics, sources, _) = GeneratorHarness.Run(Fixtures.Usings + Fixtures.Json + source);
        Assert.Empty(sources);
        return Assert.Single(diagnostics, d => d.Id == id);
    }

    [Fact]
    public void Valid_sections_have_no_diagnostics()
    {
        var (diagnostics, sources, _) = GeneratorHarness.Run(Fixtures.Sections);

        Assert.Empty(diagnostics);
        Assert.Single(sources);
    }

    [Fact]
    public void Duplicate_route_shapes_are_rejected()
    {
        var error = Single("MAESTRO001", """
            [Maestro] public class A { [Cue("fetch/user/{id}")] public User X(int id) => null!; }
            [Maestro] public class B { [Cue("FETCH/user/{userId}")] public User Y(int userId) => null!; }
            """);

        Assert.Equal("Route 'FETCH/user/{userId}' on B.Y duplicates route 'fetch/user/{id}' on A.X", error.GetMessage());
    }

    [Fact]
    public void Route_parameter_needs_a_method_parameter() =>
        Assert.Equal(
            "Route 'fetch/user/{id}' has parameter '{id}' but A.X has no parameter named 'id'",
            Single("MAESTRO002", """[Maestro] public class A { [Cue("fetch/user/{id}")] public User X(int userId) => null!; }""").GetMessage());

    [Fact]
    public void Only_one_parameter_may_come_from_the_payload() =>
        Assert.Equal(
            "A.X has more than one parameter that is not in route 'update': first, second",
            Single("MAESTRO003", """[Maestro] public class A { [Cue("update")] public User X(UpdateUser first, UpdateUser second) => null!; }""").GetMessage());

    [Fact]
    public void Route_parameter_type_must_be_parsable() =>
        Assert.Equal(
            "Parameter 'when' of A.X has type global::System.Collections.Generic.List<int>, which cannot be read from a route; use string, an enum or a type that implements ISpanParsable<T>",
            Single("MAESTRO004", """[Maestro] public class A { [Cue("at/{when}")] public User X(List<int> when) => null!; }""").GetMessage());

    [Theory]
    [InlineData("""[Maestro] public class A { [Cue("x")] public static User X() => null!; }""")]
    [InlineData("""[Maestro] public class A { [Cue("x")] internal User X() => null!; }""")]
    [InlineData("""[Maestro] public class A { [Cue("x")] public User X<T>() => null!; }""")]
    [InlineData("""[Maestro] public class A { [Cue("x/{id}")] public User X(ref int id) => null!; }""")]
    [InlineData("""[Maestro] public class A { [Cue("x")] public async void X() => await Task.Yield(); }""")]
    [InlineData("""[Maestro] public class A { [Cue("x")] public IAsyncEnumerable<User> X() => null!; }""")]
    public void Cue_methods_must_be_callable(string source) =>
        Assert.Equal("A.X must be a public, non-static, non-generic method without ref, out or in parameters, and must not be async void or return IAsyncEnumerable<T>, to use [Cue]", Single("MAESTRO005", source).GetMessage());

    [Fact]
    public void Cue_on_a_property_accessor_is_rejected() =>
        Single("MAESTRO005", """[Maestro] public class A { public User X { [Cue("x")] get => null!; } }""");

    [Fact]
    public void Cue_needs_a_section() =>
        Assert.Equal(
            "A.X has [Cue] but its class A has no [Maestro] attribute",
            Single("MAESTRO006", """public class A { [Cue("x")] public User X() => null!; }""").GetMessage());

    [Fact]
    public void Template_must_be_valid() =>
        Assert.Equal(
            "Route 'a//b' on A.X is invalid: the template has an empty segment",
            Single("MAESTRO007", """[Maestro] public class A { [Cue("a//b")] public User X() => null!; }""").GetMessage());

    [Fact]
    public void Json_types_must_be_declared() =>
        Assert.Equal(
            "Type System.Collections.Generic.List<User> is used by route 'all' but no JsonSerializerContext in this project declares [JsonSerializable(typeof(System.Collections.Generic.List<User>))]",
            Single("MAESTRO008", """[Maestro] public class A { [Cue("all")] public List<User> X() => null!; }""").GetMessage());

    [Theory]
    [InlineData("""[Maestro] public abstract class A { [Cue("x")] public User X() => null!; }""")]
    [InlineData("""[Maestro] public class A<T> { [Cue("x")] public User X() => null!; }""")]
    [InlineData("""[Maestro] public class A { public A() { } public A(int x) { } [Cue("x")] public User X() => null!; }""")]
    [InlineData("""public class Outer { [Maestro] private class A { [Cue("x")] public User X() => null!; } }""")]
    public void Sections_must_be_constructible(string source) =>
        Assert.Contains("must be a public or internal, non-abstract, non-generic class with exactly one public constructor", Single("MAESTRO009", source).GetMessage());
}
