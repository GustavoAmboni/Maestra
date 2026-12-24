using System.Diagnostics;

namespace Maestra.Policy.Tests;

public static class RepoFiles
{
    public static string Root { get; } = FindRoot();

    public static IReadOnlyList<string> Paths { get; } = ListPaths();

    static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var git = Path.Combine(dir.FullName, ".git");
            if (Directory.Exists(git) || File.Exists(git)) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("No .git found above " + AppContext.BaseDirectory);
    }

    static IReadOnlyList<string> ListPaths()
    {
        var info = new ProcessStartInfo("git", "ls-files --cached --others --exclude-standard -z")
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
        };
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException("git ls-files failed: " + error);
        return output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => File.Exists(Path.Combine(Root, p)))
            .ToList();
    }
}
