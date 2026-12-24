using System.Diagnostics;
using System.IO.Compression;

namespace Maestro.Tests.Policy;

public class PackageTests
{
    [Fact]
    public void Package_ships_the_library_and_the_generator()
    {
        var output = Directory.CreateTempSubdirectory("maestro-pack-").FullName;
        var info = new ProcessStartInfo("dotnet", ["pack", Path.Combine(RepoRoot.Path, "src", "Maestro", "Maestro.csproj"), "-c", "Release", "-o", output])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(info)!;
        var log = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, log);

        using var package = ZipFile.OpenRead(Directory.GetFiles(output, "Maestro.*.nupkg").Single());
        var entries = package.Entries.Select(e => e.FullName).ToList();

        Assert.Contains("lib/net10.0/Maestro.dll", entries);
        Assert.Contains("analyzers/dotnet/cs/Maestro.Generator.dll", entries);
    }
}
