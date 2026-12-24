namespace Maestra.Tests.Policy;

public class NoReflectionTests
{
    static readonly string[] Forbidden = ["System.Reflection", "Activator", "Type.GetType", "MakeGenericType", "GetMethod(", "GetProperty("];

    [Fact]
    public void Runtime_and_generated_code_avoid_reflection()
    {
        var files = new[] { "Maestra", "Maestra.Photino" }
            .SelectMany(project => Directory.GetFiles(Path.Combine(RepoRoot.Path, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Concat(Directory.GetFiles(Path.Combine(RepoRoot.Path, "tests", "Maestra.Tests", "obj", "Generated"), "MaestraRoutes.g.cs", SearchOption.AllDirectories))
            .ToList();

        Assert.Contains(files, f => f.EndsWith("MaestraRoutes.g.cs"));
        var offenders = files
            .SelectMany(f => Forbidden.Where(File.ReadAllText(f).Contains).Select(word => $"{Path.GetFileName(f)}: {word}"))
            .ToList();
        Assert.True(offenders.Count == 0, "Reflection found: " + string.Join(", ", offenders));
    }
}
