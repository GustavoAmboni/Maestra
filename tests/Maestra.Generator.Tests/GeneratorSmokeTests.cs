using Maestra.Generator;
using Microsoft.CodeAnalysis.CSharp;

namespace Maestra.Generator.Tests;

public class GeneratorSmokeTests
{
    [Fact]
    public void Generator_runs_on_an_empty_compilation()
    {
        var compilation = CSharpCompilation.Create("Empty");
        var driver = CSharpGeneratorDriver.Create(new MaestraGenerator()).RunGenerators(compilation);

        var result = driver.GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.GeneratedTrees);
    }
}
