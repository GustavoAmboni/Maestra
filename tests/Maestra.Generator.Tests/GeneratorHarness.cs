using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Maestra.Generator.Tests;

public static class GeneratorHarness
{
    static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
        MetadataReference.CreateFromFile(typeof(CueAttribute).Assembly.Location),
    ];

    public static (ImmutableArray<Diagnostic> Diagnostics, string[] Sources, Compilation Output) Run(string source)
    {
        var compilation = CSharpCompilation.Create(
            "Harness",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var result = CSharpGeneratorDriver.Create(new MaestraGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _)
            .GetRunResult();
        return (result.Diagnostics, result.GeneratedTrees.Select(t => t.ToString()).ToArray(), output);
    }

    public static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();
}
