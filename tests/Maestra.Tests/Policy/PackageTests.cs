using System.Diagnostics;
using System.IO.Compression;
using System.Xml.Linq;

namespace Maestra.Tests.Policy;

public sealed class PackedFeed : IDisposable
{
    public string Directory { get; } = System.IO.Directory.CreateTempSubdirectory("maestra-pack-").FullName;

    public PackedFeed()
    {
        foreach (var project in new[] { "Maestra", "Maestra.Photino" })
        {
            var (exit, log) = Dotnet.Run(null, [], "pack", Path.Combine(RepoRoot.Path, "src", project, project + ".csproj"), "-c", "Release", "-o", Directory);
            Assert.True(exit == 0, log);
        }
    }

    public string Find(string pattern) => System.IO.Directory.GetFiles(Directory).Single(f => System.Text.RegularExpressions.Regex.IsMatch(System.IO.Path.GetFileName(f), pattern));

    public void Dispose() => System.IO.Directory.Delete(Directory, recursive: true);
}

public static class Dotnet
{
    public static (int Exit, string Log) Run(string? workingDirectory, Dictionary<string, string> environment, params string[] args)
    {
        var info = new ProcessStartInfo("dotnet", args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory ?? "",
        };
        foreach (var (key, value) in environment) info.Environment[key] = value;
        info.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        using var process = Process.Start(info)!;
        var stderr = process.StandardError.ReadToEndAsync();
        var log = process.StandardOutput.ReadToEnd() + stderr.Result;
        process.WaitForExit();
        return (process.ExitCode, log);
    }
}

public class PackageTests(PackedFeed feed) : IClassFixture<PackedFeed>
{
    static string Version { get; } = XDocument.Load(Path.Combine(RepoRoot.Path, "Directory.Build.props")).Descendants("Version").Single().Value;

    static XElement Nuspec(string nupkg)
    {
        using var package = ZipFile.OpenRead(nupkg);
        using var stream = package.Entries.Single(e => e.FullName.EndsWith(".nuspec")).Open();
        return XDocument.Load(stream).Root!;
    }

    static List<string> Entries(string nupkg)
    {
        using var package = ZipFile.OpenRead(nupkg);
        return package.Entries.Select(e => e.FullName).ToList();
    }

    static string Meta(XElement nuspec, string name) =>
        nuspec.Descendants().First(e => e.Name.LocalName == name).Value;

    [Fact]
    public void Maestra_package_ships_the_library_the_generator_and_the_readme()
    {
        var entries = Entries(feed.Find(@"^Maestra\.\d.*\.nupkg$"));

        Assert.Contains("lib/net10.0/Maestra.dll", entries);
        Assert.Contains("lib/net11.0/Maestra.dll", entries);
        Assert.Contains("analyzers/dotnet/cs/Maestra.Generator.dll", entries);
        Assert.Contains("README.md", entries);
    }

    [Fact]
    public void Photino_package_ships_the_library_and_depends_on_Maestra()
    {
        var nupkg = feed.Find(@"^Maestra\.Photino\.\d.*\.nupkg$");
        var spec = Nuspec(nupkg);
        var entries = Entries(nupkg);
        var maestraVersions = spec.Descendants()
            .Where(e => e.Name.LocalName == "dependency" && (string?)e.Attribute("id") == "Maestra")
            .Select(e => e.Attribute("version")!.Value.Trim('[', ']', ','));

        Assert.Contains("lib/net10.0/Maestra.Photino.dll", entries);
        Assert.Contains("lib/net11.0/Maestra.Photino.dll", entries);
        Assert.Equal([Meta(spec, "version"), Meta(spec, "version")], maestraVersions);
    }

    [Theory]
    [InlineData(@"^Maestra\.\d.*\.nupkg$")]
    [InlineData(@"^Maestra\.Photino\.\d.*\.nupkg$")]
    public void Packages_carry_the_metadata_nuget_requires(string pattern)
    {
        var spec = Nuspec(feed.Find(pattern));

        Assert.Equal(Version, Meta(spec, "version"));
        Assert.Equal("Apache-2.0", Meta(spec, "license"));
        Assert.Equal("README.md", Meta(spec, "readme"));
        Assert.Equal("https://github.com/GustavoAmboni/Maestra", Meta(spec, "projectUrl"));
        Assert.NotEmpty(Meta(spec, "authors"));
        Assert.NotEmpty(Meta(spec, "tags"));
        Assert.Equal("git", spec.Descendants().First(e => e.Name.LocalName == "repository").Attribute("type")!.Value);
    }

    [Theory]
    [InlineData(@"^Maestra\.\d.*\.snupkg$")]
    [InlineData(@"^Maestra\.Photino\.\d.*\.snupkg$")]
    public void Packages_come_with_a_symbols_package(string pattern) =>
        Assert.Contains(Entries(feed.Find(pattern)), e => e.EndsWith(".pdb"));

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public void A_project_that_references_only_Photino_gets_the_generated_routes(string framework)
    {
        var project = Directory.CreateTempSubdirectory("maestra-consumer-").FullName;
        var packages = Directory.CreateTempSubdirectory("maestra-packages-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(project, "NuGet.config"), $"""
                <configuration>
                  <packageSources>
                    <clear />
                    <add key="local" value="{feed.Directory}" />
                    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
                  </packageSources>
                </configuration>
                """);
            File.WriteAllText(Path.Combine(project, "Consumer.csproj"), $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>{framework}</TargetFramework>
                    <ImplicitUsings>enable</ImplicitUsings>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Maestra.Photino" Version="{Version}" />
                  </ItemGroup>
                </Project>
                """);
            File.WriteAllText(Path.Combine(project, "Routes.cs"), """
                using System.Text.Json.Serialization;
                using Maestra;
                using Maestra.Generated;

                namespace Consumer;

                [Maestra]
                public class HelloSection
                {
                    [Cue("hello/{name}")]
                    public string Say(string name) => name;
                }

                [JsonSerializable(typeof(string))]
                public partial class Json : JsonSerializerContext;

                public static class Routes
                {
                    public static IRouteTable Create() => MaestraRoutes.Create(Json.Default);
                }
                """);

            var (exit, log) = Dotnet.Run(project, new() { ["NUGET_PACKAGES"] = packages }, "build", "-c", "Release");

            Assert.True(exit == 0, log);
        }
        finally
        {
            Directory.Delete(project, recursive: true);
            Directory.Delete(packages, recursive: true);
        }
    }
}
